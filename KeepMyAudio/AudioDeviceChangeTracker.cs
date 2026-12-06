using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;

namespace KeepMyAudio;

internal sealed class AudioDeviceChangeTracker : IDisposable
{
    private static readonly Guid MmDeviceEnumeratorClassId = new(
        "BCDE0395-E52F-467C-8E3D-C4579291692E"
    );
    private static readonly TimeSpan NotificationDebounce = TimeSpan.FromMilliseconds(150);

    private readonly Lock _sync = new();
    private readonly IAudioDeviceEnumerator _enumerator;
    private readonly EndpointNotificationClient _notificationClient;
    private readonly System.Threading.Timer _debounceTimer;
    private bool _refreshPending;
    private bool _refreshRunning;
    private bool _disposed;

    public AudioDeviceChangeTracker()
    {
        PInvoke
            .CoCreateInstance<IAudioDeviceEnumerator>(
                MmDeviceEnumeratorClassId,
                null,
                CLSCTX.CLSCTX_ALL,
                out _enumerator
            )
            .ThrowOnFailure();

        _notificationClient = new EndpointNotificationClient(RequestRefresh);
        _debounceTimer = new System.Threading.Timer(
            OnDebounceElapsed,
            null,
            Timeout.Infinite,
            Timeout.Infinite
        );

        try
        {
            _enumerator.RegisterEndpointNotificationCallback(_notificationClient);
        }
        catch (COMException)
        {
            _debounceTimer.Dispose();
            Marshal.ReleaseComObject(_enumerator);
            throw;
        }
    }

    public event Action<IReadOnlyList<AudioOutputDevice>>? DevicesChanged;
    public event Action<COMException>? RefreshFailed;

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _debounceTimer.Dispose();
        }

        try
        {
            _enumerator.UnregisterEndpointNotificationCallback(_notificationClient);
        }
        finally
        {
            Marshal.ReleaseComObject(_enumerator);
            GC.KeepAlive(_notificationClient);
        }
    }

    private void RequestRefresh()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _refreshPending = true;
            _debounceTimer.Change(NotificationDebounce, Timeout.InfiniteTimeSpan);
        }
    }

    private void OnDebounceElapsed(object? state)
    {
        lock (_sync)
        {
            if (_disposed || _refreshRunning)
            {
                return;
            }

            _refreshPending = false;
            _refreshRunning = true;
        }

        _ = RefreshDevicesAsync();
    }

    private async Task RefreshDevicesAsync()
    {
        try
        {
            var devices = await Task.Run(AudioOutputDevice.GetDevices).ConfigureAwait(false);
            if (!IsDisposed())
            {
                DevicesChanged?.Invoke(devices);
            }
        }
        catch (COMException exception)
        {
            if (!IsDisposed())
            {
                RefreshFailed?.Invoke(exception);
            }
        }
        finally
        {
            lock (_sync)
            {
                _refreshRunning = false;
                if (!_disposed && _refreshPending)
                {
                    _debounceTimer.Change(NotificationDebounce, Timeout.InfiniteTimeSpan);
                }
            }
        }
    }

    private bool IsDisposed()
    {
        lock (_sync)
        {
            return _disposed;
        }
    }

    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    private sealed class EndpointNotificationClient(Action requestRefresh)
        : IAudioEndpointNotificationClient
    {
        public int OnDeviceStateChanged(string deviceId, DEVICE_STATE newState)
        {
            requestRefresh();
            return 0;
        }

        public int OnDeviceAdded(string deviceId)
        {
            requestRefresh();
            return 0;
        }

        public int OnDeviceRemoved(string deviceId)
        {
            requestRefresh();
            return 0;
        }

        public int OnDefaultDeviceChanged(EDataFlow flow, ERole role, string? defaultDeviceId)
        {
            if (flow == EDataFlow.eRender)
            {
                requestRefresh();
            }

            return 0;
        }

        public int OnPropertyValueChanged(string deviceId, PROPERTYKEY key)
        {
            requestRefresh();
            return 0;
        }
    }

    [ComVisible(true)]
    [Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointNotificationClient
    {
        [PreserveSig]
        int OnDeviceStateChanged(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            DEVICE_STATE newState
        );

        [PreserveSig]
        int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

        [PreserveSig]
        int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

        [PreserveSig]
        int OnDefaultDeviceChanged(
            EDataFlow flow,
            ERole role,
            [MarshalAs(UnmanagedType.LPWStr)] string? defaultDeviceId
        );

        [PreserveSig]
        int OnPropertyValueChanged(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            PROPERTYKEY key
        );
    }

    // Keep this paired with the managed callback interface above; CsWin32's IMMDeviceEnumerator
    // requires its imported IMMNotificationClient, which this callback cannot implement.
    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioDeviceEnumerator
    {
        void EnumAudioEndpoints(
            EDataFlow dataFlow,
            DEVICE_STATE stateMask,
            out IMMDeviceCollection devices
        );

        void GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);

        void GetDevice([MarshalAs(UnmanagedType.LPWStr)] string deviceId, out IMMDevice device);

        void RegisterEndpointNotificationCallback(IAudioEndpointNotificationClient client);

        void UnregisterEndpointNotificationCallback(IAudioEndpointNotificationClient client);
    }
}
