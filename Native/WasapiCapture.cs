using System.Runtime.InteropServices;

namespace Sotto.Native;

public enum CaptureFailureKind
{
    None,
    AccessDenied,
    NoDevice,
    DeviceInUse,
    ServiceNotRunning,
    DeviceInvalidated,
    UnsupportedFormat,
    EndpointFailed,
    TimedOut,
    Other
}

public sealed record CaptureFailure(
    CaptureFailureKind Kind,
    int HResult,
    string Title,
    string Message,
    string Detail);

public sealed record CaptureStartResult(
    bool Succeeded,
    string? DeviceId = null,
    string? DeviceName = null,
    CaptureFailure? Failure = null);

internal sealed class WasapiCapture : IDisposable
{
    private const int ClsCtxAll = 23;
    private const int ECapture = 1;
    private const int EConsole = 0;
    private const int EMultimedia = 1;
    private const int ECommunications = 2;
    private const int DeviceStateActive = 1;
    private const int AudclntSharemodeShared = 0;
    private const int AudclntStreamflagsEventcallback = 0x00040000;
    private const int WaveFormatIeeeFloat = 3;
    private const int WaveFormatExtensible = 0xFFFE;
    private const int StartTimeoutMs = 6000;

    private const int HrAccessDenied = unchecked((int)0x80070005);
    private const int HrNotFound = unchecked((int)0x80070490);
    private const int HrRpcServerUnavailable = unchecked((int)0x800706BA);
    private const int HrDeviceInvalidated = unchecked((int)0x88890004);
    private const int HrUnsupportedFormat = unchecked((int)0x88890008);
    private const int HrDeviceInUse = unchecked((int)0x8889000A);
    private const int HrEndpointCreateFailed = unchecked((int)0x8889000F);
    private const int HrServiceNotRunning = unchecked((int)0x88890010);
    private const int HrBufferSizeNotAligned = unchecked((int)0x88890019);
    private const int HrResourcesInvalidated = unchecked((int)0x88890026);

    private static readonly Guid KsdSubformatIeeeFloat = new("00000003-0000-0010-8000-00aa00389b71");

    private readonly object _gate = new();
    private Thread? _thread;
    private volatile bool _running;
    private ManualResetEventSlim? _stopSignal;
    private byte[] _scratch = Array.Empty<byte>();

    public event Action<float>? LevelChanged;
    public event Action<CaptureFailure>? Failed;
    public event Action? DeviceLost;

    public bool IsRunning => _running;

    public CaptureStartResult TryStart(string? deviceId = null)
    {
        TaskCompletionSource<CaptureStartResult> ready;
        ManualResetEventSlim stopSignal;
        string requestedId = deviceId ?? "";

        lock (_gate)
        {
            if (_running)
                return new CaptureStartResult(true);

            ready = new TaskCompletionSource<CaptureStartResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            stopSignal = new ManualResetEventSlim(false);
            _stopSignal = stopSignal;
            _running = true;
            _thread = new Thread(() => CaptureLoop(requestedId, ready, stopSignal))
            {
                IsBackground = true,
                Name = "Sotto.Mic"
            };
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        if (ready.Task.Wait(StartTimeoutMs))
        {
            var result = ready.Task.Result;
            if (result.Succeeded && _running)
                return result;

            Stop();
            return result;
        }

        Stop();
        var timeoutFailure = new CaptureFailure(
            CaptureFailureKind.TimedOut,
            0,
            "Microphone did not respond",
            "The microphone took too long to start. This can happen while a Bluetooth headset or USB microphone is waking up. Try again or pick another input.",
            $"Start timed out after {StartTimeoutMs} ms.");
        return new CaptureStartResult(false, Failure: timeoutFailure);
    }

    public void Stop()
    {
        Thread? thread;
        ManualResetEventSlim? stopSignal;

        lock (_gate)
        {
            _running = false;
            thread = _thread;
            _thread = null;
            stopSignal = _stopSignal;
            _stopSignal = null;
        }

        try
        {
            stopSignal?.Set();
        }
        catch (ObjectDisposedException)
        {
        }

        if (thread != null && thread != Thread.CurrentThread)
            thread.Join(1500);
    }

    public void Dispose() => Stop();

    private void CaptureLoop(string requestedId, TaskCompletionSource<CaptureStartResult> ready, ManualResetEventSlim stopSignal)
    {
        AudioDevices.IMMDeviceEnumerator? enumerator = null;
        AudioDevices.IMMDevice? device = null;
        IAudioClient? client = null;
        IAudioCaptureClient? capture = null;
        IntPtr formatPtr = IntPtr.Zero;
        EventWaitHandle? frameEvent = null;
        bool started = false;

        try
        {
            enumerator = (AudioDevices.IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            device = ResolveDevice(enumerator, requestedId, out int resolveHr);
            if (device == null)
            {
                var failure = Classify(resolveHr, "No active microphone device was found.");
                _running = false;
                ready.TrySetResult(new CaptureStartResult(false, Failure: failure));
                return;
            }

            device.GetId(out string openedId);
            string openedName = AudioDevices.ReadName(device) ?? "the default microphone";

            bool useEventCallback;
            (client, formatPtr, useEventCallback) = InitializeAudioClient(device);

            var format = Marshal.PtrToStructure<WaveFormatEx>(formatPtr);
            if (useEventCallback)
            {
                frameEvent = new EventWaitHandle(false, EventResetMode.AutoReset);
                Marshal.ThrowExceptionForHR(client.SetEventHandle(frameEvent.SafeWaitHandle.DangerousGetHandle()));
            }

            var captureIid = typeof(IAudioCaptureClient).GUID;
            Marshal.ThrowExceptionForHR(client.GetService(ref captureIid, out var captureObj));
            capture = (IAudioCaptureClient)captureObj;
            Marshal.ThrowExceptionForHR(client.Start());

            started = true;
            ready.TrySetResult(new CaptureStartResult(true, openedId, openedName));

            int channels = Math.Max(1, (int)format.Channels);
            int bits = format.BitsPerSample;
            bool isFloat = IsFloatFormat(formatPtr, format);
            WaitHandle[]? eventHandles = frameEvent != null ? [frameEvent, stopSignal.WaitHandle] : null;

            while (_running)
            {
                if (eventHandles != null)
                    WaitHandle.WaitAny(eventHandles, 50);
                else
                    stopSignal.Wait(15);

                if (!_running)
                    break;

                Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out var packet));
                while (packet > 0 && _running)
                {
                    Marshal.ThrowExceptionForHR(capture.GetBuffer(out var data, out var frames, out var flags, out _, out _));
                    float rms = 0;
                    if (frames > 0 && data != IntPtr.Zero && (flags & 0x2) == 0)
                        rms = ComputeRms(data, (int)frames, channels, bits, isFloat);
                    Marshal.ThrowExceptionForHR(capture.ReleaseBuffer(frames));

                    LevelChanged?.Invoke(rms);
                    Marshal.ThrowExceptionForHR(capture.GetNextPacketSize(out packet));
                }
            }

            client.Stop();
        }
        catch (Exception ex)
        {
            _running = false;
            var failure = Classify(ex.HResult, ex.Message);
            if (!started)
            {
                ready.TrySetResult(new CaptureStartResult(false, Failure: failure));
            }
            else if (IsDeviceLost(ex.HResult))
            {
                DeviceLost?.Invoke();
            }
            else
            {
                Failed?.Invoke(failure);
            }
        }
        finally
        {
            if (formatPtr != IntPtr.Zero)
                Marshal.FreeCoTaskMem(formatPtr);
            if (capture != null)
                Marshal.ReleaseComObject(capture);
            if (client != null)
                Marshal.ReleaseComObject(client);
            if (device != null)
                Marshal.ReleaseComObject(device);
            if (enumerator != null)
                Marshal.ReleaseComObject(enumerator);
            frameEvent?.Dispose();
            stopSignal.Dispose();
        }
    }

    private static AudioDevices.IMMDevice? ResolveDevice(AudioDevices.IMMDeviceEnumerator enumerator, string requestedId, out int lastHr)
    {
        lastHr = HrNotFound;

        if (!string.IsNullOrWhiteSpace(requestedId))
        {
            int hr = enumerator.GetDevice(requestedId, out var chosen);
            if (hr == 0 && chosen != null)
            {
                if (IsDeviceActive(chosen))
                    return chosen;
                Marshal.ReleaseComObject(chosen);
                lastHr = HrDeviceInvalidated;
            }
            else
            {
                lastHr = hr;
            }
        }

        foreach (int role in new[] { EConsole, ECommunications, EMultimedia })
        {
            int hr = enumerator.GetDefaultAudioEndpoint(ECapture, role, out var defDevice);
            if (hr == 0 && defDevice != null)
            {
                if (IsDeviceActive(defDevice))
                    return defDevice;
                Marshal.ReleaseComObject(defDevice);
                lastHr = HrDeviceInvalidated;
            }
            else if (hr != HrNotFound)
            {
                lastHr = hr;
            }
        }

        int enumHr = enumerator.EnumAudioEndpoints(ECapture, DeviceStateActive, out var collection);
        if (enumHr == 0 && collection != null)
        {
            try
            {
                collection.GetCount(out uint count);
                for (uint i = 0; i < count; i++)
                {
                    if (collection.Item(i, out var candidate) == 0 && candidate != null)
                    {
                        if (IsDeviceActive(candidate))
                            return candidate;
                        Marshal.ReleaseComObject(candidate);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(collection);
            }
        }
        else if (enumHr != 0)
        {
            lastHr = enumHr;
        }

        return null;
    }

    private static bool IsDeviceActive(AudioDevices.IMMDevice device) =>
        device.GetState(out int state) == 0 && state == DeviceStateActive;

    private static (IAudioClient Client, IntPtr FormatPtr, bool UseEventCallback) InitializeAudioClient(AudioDevices.IMMDevice device)
    {
        var iid = typeof(IAudioClient).GUID;
        Marshal.ThrowExceptionForHR(device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out var clientObj));
        var client = (IAudioClient)clientObj;
        IntPtr formatPtr = IntPtr.Zero;

        try
        {
            Marshal.ThrowExceptionForHR(client.GetMixFormat(out formatPtr));
            long bufferDuration = 2_000_000;
            if (client.GetDevicePeriod(out long defaultPeriod, out _) == 0 && defaultPeriod > 0)
                bufferDuration = Math.Max(defaultPeriod * 2, 1_000_000);

            int hr = client.Initialize(
                AudclntSharemodeShared,
                AudclntStreamflagsEventcallback,
                bufferDuration,
                0,
                formatPtr,
                IntPtr.Zero);

            if (hr == 0)
                return (client, formatPtr, true);

            if (hr == HrAccessDenied || hr == HrDeviceInUse || hr == HrServiceNotRunning)
                Marshal.ThrowExceptionForHR(hr);

            IntPtr closestPtr = IntPtr.Zero;
            int supportHr = client.IsFormatSupported(AudclntSharemodeShared, formatPtr, out closestPtr);
            if (supportHr == 1 && closestPtr != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(formatPtr);
                formatPtr = closestPtr;
            }
            else if (closestPtr != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(closestPtr);
            }

            Marshal.ReleaseComObject(client);
            client = null;

            Marshal.ThrowExceptionForHR(device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out var fallbackObj));
            client = (IAudioClient)fallbackObj;

            hr = client.Initialize(
                AudclntSharemodeShared,
                0,
                2_000_000,
                0,
                formatPtr,
                IntPtr.Zero);

            Marshal.ThrowExceptionForHR(hr);
            return (client, formatPtr, false);
        }
        catch
        {
            if (formatPtr != IntPtr.Zero)
                Marshal.FreeCoTaskMem(formatPtr);
            if (client != null)
                Marshal.ReleaseComObject(client);
            throw;
        }
    }

    internal static CaptureFailure Classify(int hr, string detail)
    {
        return hr switch
        {
            HrAccessDenied => new CaptureFailure(
                CaptureFailureKind.AccessDenied,
                hr,
                "Microphone access denied",
                "Windows blocked microphone access for desktop apps. Turn on microphone access in Settings, Privacy and security, Microphone, then enable voice activation again.",
                detail),

            HrNotFound => new CaptureFailure(
                CaptureFailureKind.NoDevice,
                hr,
                "No microphone found",
                "Windows could not find an active microphone. Connect or enable an input device in Sound settings, then try again.",
                detail),

            HrDeviceInUse => new CaptureFailure(
                CaptureFailureKind.DeviceInUse,
                hr,
                "Microphone is in use",
                "Another app has opened this microphone in exclusive mode. Close that app, pick another input, or turn off exclusive mode in Windows Sound settings.",
                detail),

            HrServiceNotRunning or HrRpcServerUnavailable => new CaptureFailure(
                CaptureFailureKind.ServiceNotRunning,
                hr,
                "Windows Audio is not running",
                "The Windows Audio service is stopped or unavailable. Start the Windows Audio service, then enable voice activation again.",
                detail),

            HrDeviceInvalidated or HrResourcesInvalidated => new CaptureFailure(
                CaptureFailureKind.DeviceInvalidated,
                hr,
                "Microphone unavailable",
                "The selected microphone was disconnected or disabled. Choose an active input device and try again.",
                detail),

            HrUnsupportedFormat or HrBufferSizeNotAligned => new CaptureFailure(
                CaptureFailureKind.UnsupportedFormat,
                hr,
                "Microphone format unsupported",
                "Windows could not open this microphone in shared mode with its current audio format. Try another input or reset the device format in Sound settings.",
                detail),

            HrEndpointCreateFailed => new CaptureFailure(
                CaptureFailureKind.EndpointFailed,
                hr,
                "Could not open microphone",
                "Windows could not initialize this microphone endpoint. Try another input, reconnect the microphone, or disable audio enhancements for it in Sound settings.",
                detail),

            _ => new CaptureFailure(
                CaptureFailureKind.Other,
                hr,
                "Could not start microphone",
                $"Windows returned an error while starting microphone capture (0x{unchecked((uint)hr):X8}). {detail}",
                detail)
        };
    }

    private static bool IsDeviceLost(int hr) =>
        hr == HrDeviceInvalidated || hr == HrResourcesInvalidated;

    private static bool IsFloatFormat(IntPtr formatPtr, WaveFormatEx format)
    {
        if (format.FormatTag == WaveFormatIeeeFloat)
            return true;
        if (format.FormatTag == WaveFormatExtensible && format.ExtraSize >= 22)
        {
            var sub = Marshal.PtrToStructure<Guid>(formatPtr + 24);
            return sub == KsdSubformatIeeeFloat;
        }
        return false;
    }

    private float ComputeRms(IntPtr data, int frames, int channels, int bits, bool isFloat)
    {
        if (frames <= 0 || channels <= 0)
            return 0;

        int bytesPerSample = bits / 8;
        if (bytesPerSample is not (2 or 3 or 4))
            return 0;

        int totalBytes = frames * channels * bytesPerSample;
        if (_scratch.Length < totalBytes)
            _scratch = new byte[totalBytes];
        Marshal.Copy(data, _scratch, 0, totalBytes);

        int stride = channels * bytesPerSample;
        float maxRms = 0;

        for (int ch = 0; ch < channels; ch++)
        {
            double sum = 0;
            int offset = ch * bytesPerSample;

            if (isFloat && bits == 32)
            {
                for (int i = 0; i < frames; i++)
                {
                    float s = BitConverter.ToSingle(_scratch, offset + i * stride);
                    sum += s * s;
                }
            }
            else if (bits == 16)
            {
                for (int i = 0; i < frames; i++)
                {
                    float s = BitConverter.ToInt16(_scratch, offset + i * stride) / 32768f;
                    sum += s * s;
                }
            }
            else if (bits == 24)
            {
                for (int i = 0; i < frames; i++)
                {
                    int idx = offset + i * stride;
                    int raw = _scratch[idx] | (_scratch[idx + 1] << 8) | ((sbyte)_scratch[idx + 2] << 16);
                    float s = raw / 8388608f;
                    sum += s * s;
                }
            }
            else if (bits == 32)
            {
                for (int i = 0; i < frames; i++)
                {
                    float s = BitConverter.ToInt32(_scratch, offset + i * stride) / 2147483648f;
                    sum += s * s;
                }
            }

            float rms = (float)Math.Sqrt(sum / frames);
            if (rms > maxRms)
                maxRms = rms;
        }

        return maxRms;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorCom
    {
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        [PreserveSig] int Initialize(int shareMode, int streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
        [PreserveSig] int GetBufferSize(out uint bufferFrames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint padding);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
        [PreserveSig] int GetMixFormat(out IntPtr format);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr handle);
        [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out int flags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint frames);
        [PreserveSig] int GetNextPacketSize(out uint frames);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct WaveFormatEx
    {
        public ushort FormatTag;
        public ushort Channels;
        public uint SamplesPerSec;
        public uint AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort ExtraSize;
    }
}
