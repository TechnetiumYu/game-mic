using System.Runtime.InteropServices;

namespace Audio2Mic.Services;

internal sealed class DefaultAudioDeviceService
{
    private enum ERole
    {
        Console = 0,
        Multimedia = 1,
        Communications = 2
    }

    [ComImport]
    [Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    private sealed class PolicyConfigClient
    {
    }

    [ComImport]
    [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        int GetMixFormat();
        int GetDeviceFormat();
        int ResetDeviceFormat();
        int SetDeviceFormat();
        int GetProcessingPeriod();
        int SetProcessingPeriod();
        int GetShareMode();
        int SetShareMode();
        int GetPropertyValue();
        int SetPropertyValue();
        [PreserveSig]
        int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, ERole role);
    }

    internal void SetDefaultCapture(string deviceId)
    {
        var policy = (IPolicyConfig)(object)new PolicyConfigClient();
        try
        {
            foreach (ERole role in Enum.GetValues(typeof(ERole)))
            {
                var result = policy.SetDefaultEndpoint(deviceId, role);
                if (result != 0)
                    Marshal.ThrowExceptionForHR(result);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(policy);
        }
    }
}
