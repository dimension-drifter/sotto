using System.Runtime.InteropServices;

namespace Sotto.Native;

internal sealed class AudioDeviceWatch : IDisposable
{
    private readonly AudioDevices.IMMDeviceEnumerator _enumerator;
    private readonly NotifySink _sink;
    private bool _registered;

    public event Action? Changed;

    public AudioDeviceWatch()
    {
        _enumerator = (AudioDevices.IMMDeviceEnumerator)new AudioDevices.MMDeviceEnumeratorCom();
        _sink = new NotifySink(() => Changed?.Invoke());
        _registered = _enumerator.RegisterEndpointNotificationCallback(_sink) == 0;
    }

    public void Dispose()
    {
        if (_registered)
        {
            _enumerator.UnregisterEndpointNotificationCallback(_sink);
            _registered = false;
        }
        Marshal.ReleaseComObject(_enumerator);
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    private sealed class NotifySink : AudioDevices.IMMNotificationClient
    {
        private readonly Action _changed;

        public NotifySink(Action changed) => _changed = changed;

        public int OnDeviceStateChanged(string deviceId, int newState)
        {
            _changed();
            return 0;
        }

        public int OnDeviceAdded(string deviceId)
        {
            _changed();
            return 0;
        }

        public int OnDeviceRemoved(string deviceId)
        {
            _changed();
            return 0;
        }

        public int OnDefaultDeviceChanged(int flow, int role, string defaultDeviceId)
        {
            _changed();
            return 0;
        }

        public int OnPropertyValueChanged(string deviceId, AudioDevices.PropertyKey key)
        {
            return 0;
        }
    }
}
