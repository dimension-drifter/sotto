using System.Runtime.InteropServices;

namespace NotchPrompter.Native;

internal sealed class WasapiCapture : IDisposable
{
    private const int ClsCtxAll = 23;
    private const int ECapture = 1;
    private const int EConsole = 0;
    private const int AudclntSharemodeShared = 0;
    private const int AudclntStreamflagsEventcallback = 0x00040000;
    private const int WaveFormatIeeeFloat = 3;
    private const int WaveFormatPcm = 1;
    private const int WaveFormatExtensible = 0xFFFE;

    private readonly object _gate = new();
    private Thread? _thread;
    private volatile bool _running;
    private AutoResetEvent? _ready;
    private string _deviceId = "";

    public event Action<float>? LevelChanged;
    public event Action<string>? Failed;
    public event Action? DeviceLost;

    public bool IsRunning => _running;

    public bool TryStart(string? deviceId = null)
    {
        lock (_gate)
        {
            if (_running)
                return true;

            _deviceId = deviceId ?? "";
            _ready = new AutoResetEvent(false);
            _running = true;
            _thread = new Thread(CaptureLoop)
            {
                IsBackground = true,
                Name = "Sotto.Mic"
            };
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        if (_ready!.WaitOne(2000) && _running)
            return true;

        Stop();
        return false;
    }

    public void Stop()
    {
        _running = false;
        _thread?.Join(1000);
        _thread = null;
        _ready?.Dispose();
        _ready = null;
    }

    public void Dispose() => Stop();

    private void CaptureLoop()
    {
        IMMDeviceEnumerator? enumerator = null;
        IMMDevice? device = null;
        IAudioClient? client = null;
        IAudioCaptureClient? capture = null;
        IntPtr formatPtr = IntPtr.Zero;
        EventWaitHandle? frameEvent = null;

        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            if (!string.IsNullOrWhiteSpace(_deviceId))
                Marshal.ThrowExceptionForHR(enumerator.GetDevice(_deviceId, out device));
            else
                Marshal.ThrowExceptionForHR(enumerator.GetDefaultAudioEndpoint(ECapture, EConsole, out device));
            var iid = typeof(IAudioClient).GUID;
            Marshal.ThrowExceptionForHR(device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out var clientObj));
            client = (IAudioClient)clientObj;
            Marshal.ThrowExceptionForHR(client.GetMixFormat(out formatPtr));
            var format = Marshal.PtrToStructure<WaveFormatEx>(formatPtr);

            long bufferDuration = 2_000_000;
            Marshal.ThrowExceptionForHR(client.Initialize(
                AudclntSharemodeShared,
                AudclntStreamflagsEventcallback,
                bufferDuration,
                0,
                formatPtr,
                IntPtr.Zero));

            frameEvent = new EventWaitHandle(false, EventResetMode.AutoReset);
            Marshal.ThrowExceptionForHR(client.SetEventHandle(frameEvent.SafeWaitHandle.DangerousGetHandle()));

            var captureIid = typeof(IAudioCaptureClient).GUID;
            Marshal.ThrowExceptionForHR(client.GetService(ref captureIid, out var captureObj));
            capture = (IAudioCaptureClient)captureObj;
            Marshal.ThrowExceptionForHR(client.Start());
            _ready?.Set();

            int channels = Math.Max(1, (int)format.Channels);
            int bits = format.BitsPerSample;
            bool isFloat = IsFloatFormat(formatPtr, format);

            while (_running)
            {
                frameEvent.WaitOne(50);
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
            if (IsDeviceLost(ex))
                DeviceLost?.Invoke();
            else
                Failed?.Invoke(ex.Message);
            _ready?.Set();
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
        }
    }

    private static bool IsDeviceLost(Exception ex)
    {
        int hr = ex.HResult;
        return hr == unchecked((int)0x88890004) || hr == unchecked((int)0x88890026);
    }

    private static bool IsFloatFormat(IntPtr formatPtr, WaveFormatEx format)
    {
        if (format.FormatTag == WaveFormatIeeeFloat)
            return true;
        if (format.FormatTag == WaveFormatExtensible && format.ExtraSize >= 22)
        {
            var sub = Marshal.PtrToStructure<Guid>(formatPtr + 24);
            return sub == new Guid("00000003-0000-0010-8000-00aa00389b71");
        }
        return false;
    }

    private static float ComputeRms(IntPtr data, int frames, int channels, int bits, bool isFloat)
    {
        double sum = 0;
        int count = frames;
        if (count <= 0)
            return 0;

        if (isFloat && bits == 32)
        {
            var samples = new float[frames * channels];
            Marshal.Copy(data, samples, 0, samples.Length);
            for (int i = 0; i < frames; i++)
            {
                float s = samples[i * channels];
                sum += s * s;
            }
        }
        else if (bits == 16)
        {
            var samples = new short[frames * channels];
            Marshal.Copy(data, samples, 0, samples.Length);
            for (int i = 0; i < frames; i++)
            {
                float s = samples[i * channels] / 32768f;
                sum += s * s;
            }
        }
        else if (bits == 32)
        {
            var samples = new int[frames * channels];
            Marshal.Copy(data, samples, 0, samples.Length);
            for (int i = 0; i < frames; i++)
            {
                float s = samples[i * channels] / 2147483648f;
                sum += s * s;
            }
        }
        else
        {
            return 0;
        }

        return (float)Math.Sqrt(sum / count);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorCom
    {
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object activated);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int state);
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

    [StructLayout(LayoutKind.Sequential)]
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
