using System.Runtime.InteropServices;

namespace SoundMgr.Core;

public enum ERole
{
    eConsole         = 0,
    eMultimedia      = 1,
    eCommunications  = 2,
}

[Guid("f8679f50-850a-41cf-9c72-430f290290c8")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IPolicyConfig
{
    [PreserveSig] int GetMixFormat(string pszDeviceName, IntPtr ppFormat);
    [PreserveSig] int GetDeviceFormat(string pszDeviceName, bool bDefault, IntPtr ppFormat);
    [PreserveSig] int ResetDeviceFormat(string pszDeviceName);
    [PreserveSig] int SetDeviceFormat(string pszDeviceName, IntPtr pEndpointFormat, IntPtr MixFormat);
    [PreserveSig] int GetProcessingPeriod(string pszDeviceName, bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
    [PreserveSig] int SetProcessingPeriod(string pszDeviceName, IntPtr pmftPeriod);
    [PreserveSig] int GetShareMode(string pszDeviceName, IntPtr pMode);
    [PreserveSig] int SetShareMode(string pszDeviceName, IntPtr mode);
    [PreserveSig] int GetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr pKey, IntPtr pv);
    [PreserveSig] int SetPropertyValue(string pszDeviceName, bool bFxStore, IntPtr pKey, IntPtr pv);
    [PreserveSig] int SetDefaultEndpoint(string pszDeviceName, ERole role);
    [PreserveSig] int SetEndpointVisibility(string pszDeviceName, bool bVisible);
}

[ComImport]
[Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
internal class CPolicyConfigClient { }

public static class PolicyConfigClient
{
    
    public static bool SetDefaultEndpoint(string deviceId, ERole role)
    {
        try
        {
            var policyConfig = (IPolicyConfig)new CPolicyConfigClient();
            var hr = policyConfig.SetDefaultEndpoint(deviceId, role);
            Marshal.ReleaseComObject(policyConfig);
            return hr == 0;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[PolicyConfig] SetDefaultEndpoint failed: {ex.Message}");
            return false;
        }
    }

    public static void SetDefaultEndpointAllRoles(string deviceId)
    {
        SetDefaultEndpoint(deviceId, ERole.eConsole);
        SetDefaultEndpoint(deviceId, ERole.eMultimedia);
        SetDefaultEndpoint(deviceId, ERole.eCommunications);
    }
}
