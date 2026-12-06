using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Media.Audio;
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell.PropertiesSystem;

namespace KeepMyAudio;

public sealed record AudioOutputDevice(
    string Id,
    string FriendlyName,
    string DeviceDescription,
    bool IsDefaultConsole,
    bool IsDefaultMultimedia,
    bool IsDefaultCommunications
)
{
    public bool IsDefault => IsDefaultConsole || IsDefaultMultimedia;

    public static IReadOnlyList<AudioOutputDevice> GetDevices() => AudioDevice.GetOutputDevices();

    public void SetDefault() => AudioDevice.SetDefaultOutputAndCommunicationDevice(Id);
}

internal static class AudioDevice
{
    private const int HResultNotFound = unchecked((int)0x80070490);
    private static readonly Guid MmDeviceEnumeratorClassId = new(
        "BCDE0395-E52F-467C-8E3D-C4579291692E"
    );
    private static readonly Guid PolicyConfigClientClassId = new(
        "870AF99C-171D-4F9E-AF0D-E63DF40C2BC9"
    );

    public static unsafe IReadOnlyList<AudioOutputDevice> GetOutputDevices()
    {
        PInvoke
            .CoCreateInstance<IMMDeviceEnumerator>(
                MmDeviceEnumeratorClassId,
                null,
                CLSCTX.CLSCTX_ALL,
                out var enumerator
            )
            .ThrowOnFailure();

        try
        {
            var defaultConsoleId = GetDefaultEndpointId(enumerator, ERole.eConsole);
            var defaultMultimediaId = GetDefaultEndpointId(enumerator, ERole.eMultimedia);
            var defaultCommunicationsId = GetDefaultEndpointId(enumerator, ERole.eCommunications);

            enumerator.EnumAudioEndpoints(
                EDataFlow.eRender,
                DEVICE_STATE.DEVICE_STATE_ACTIVE,
                out var collection
            );

            try
            {
                collection.GetCount(out var count);
                var devices = new List<AudioOutputDevice>(checked((int)count));

                for (uint index = 0; index < count; index++)
                {
                    collection.Item(index, out var device);

                    try
                    {
                        device.GetId(out var deviceId);
                        string id;
                        try
                        {
                            id = deviceId.ToString();
                        }
                        finally
                        {
                            PInvoke.CoTaskMemFree(deviceId);
                        }

                        device.OpenPropertyStore(STGM.STGM_READ, out var properties);
                        try
                        {
                            devices.Add(
                                new AudioOutputDevice(
                                    id,
                                    ReadStringProperty(
                                        properties,
                                        PInvoke.PKEY_Device_FriendlyName
                                    ),
                                    ReadStringProperty(properties, PInvoke.PKEY_Device_DeviceDesc),
                                    IsSameDevice(id, defaultConsoleId),
                                    IsSameDevice(id, defaultMultimediaId),
                                    IsSameDevice(id, defaultCommunicationsId)
                                )
                            );
                        }
                        finally
                        {
                            Marshal.ReleaseComObject(properties);
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(device);
                    }
                }

                return devices;
            }
            finally
            {
                Marshal.ReleaseComObject(collection);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(enumerator);
        }
    }

    public static void SetDefaultOutputAndCommunicationDevice(string deviceId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceId);

        PInvoke
            .CoCreateInstance<IPolicyConfig>(
                PolicyConfigClientClassId,
                null,
                CLSCTX.CLSCTX_ALL,
                out var policyConfig
            )
            .ThrowOnFailure();

        try
        {
            SetDefaultEndpoint(policyConfig, deviceId, ERole.eConsole);
            SetDefaultEndpoint(policyConfig, deviceId, ERole.eMultimedia);
            SetDefaultEndpoint(policyConfig, deviceId, ERole.eCommunications);
        }
        finally
        {
            Marshal.ReleaseComObject(policyConfig);
        }
    }

    private static unsafe string ReadStringProperty(IPropertyStore properties, PROPERTYKEY key)
    {
        properties.GetValue(key, out var value);
        try
        {
            PInvoke.PropVariantToStringAlloc(in value, out var stringValue).ThrowOnFailure();
            try
            {
                return stringValue.ToString();
            }
            finally
            {
                PInvoke.CoTaskMemFree(stringValue);
            }
        }
        finally
        {
            PInvoke.PropVariantClear(ref value).ThrowOnFailure();
        }
    }

    private static unsafe string? GetDefaultEndpointId(IMMDeviceEnumerator enumerator, ERole role)
    {
        IMMDevice device;
        try
        {
            enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, role, out device);
        }
        catch (COMException exception) when (exception.ErrorCode == HResultNotFound)
        {
            return null;
        }

        try
        {
            device.GetId(out var deviceId);
            try
            {
                return deviceId.ToString();
            }
            finally
            {
                PInvoke.CoTaskMemFree(deviceId);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static bool IsSameDevice(string deviceId, string? defaultDeviceId) =>
        string.Equals(deviceId, defaultDeviceId, StringComparison.OrdinalIgnoreCase);

    private static void SetDefaultEndpoint(
        IPolicyConfig policyConfig,
        string deviceId,
        ERole role
    ) => policyConfig.SetDefaultEndpoint(deviceId, role);

    [ComImport]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        // Keep all preceding slots in order; only SetDefaultEndpoint is called.
        void GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId, out IntPtr format);

        void GetDeviceFormat(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            [MarshalAs(UnmanagedType.Bool)] bool isDefault,
            out IntPtr format
        );

        void ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string deviceId);

        void SetDeviceFormat(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            IntPtr endpointFormat,
            IntPtr mixFormat
        );

        void GetProcessingPeriod(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            [MarshalAs(UnmanagedType.Bool)] bool isDefault,
            IntPtr defaultPeriod,
            IntPtr minimumPeriod
        );

        void SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr period);

        void GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);

        void SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string deviceId, IntPtr mode);

        void GetPropertyValue(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            [MarshalAs(UnmanagedType.Bool)] bool isFxStore,
            IntPtr key,
            IntPtr value
        );

        void SetPropertyValue(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            [MarshalAs(UnmanagedType.Bool)] bool isFxStore,
            IntPtr key,
            IntPtr value
        );

        void SetDefaultEndpoint(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            [MarshalAs(UnmanagedType.U4)] ERole role
        );

        void SetEndpointVisibility(
            [MarshalAs(UnmanagedType.LPWStr)] string deviceId,
            [MarshalAs(UnmanagedType.Bool)] bool isVisible
        );
    }
}
