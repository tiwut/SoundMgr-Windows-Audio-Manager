using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using SoundMgr.Models;
using System.Text.RegularExpressions;

namespace SoundMgr.Core;

public class AudioDeviceService : IDisposable, IMMNotificationClient
{
    private readonly MMDeviceEnumerator _enumerator;

    public event EventHandler? DevicesChanged;

    public AudioDeviceService()
    {
        _enumerator = new MMDeviceEnumerator();
        _enumerator.RegisterEndpointNotificationCallback(this);
    }

    public void OnDeviceAdded(string deviceId) => DevicesChanged?.Invoke(this, EventArgs.Empty);
    public void OnDeviceRemoved(string deviceId) => DevicesChanged?.Invoke(this, EventArgs.Empty);
    public void OnDeviceStateChanged(string deviceId, DeviceState newState) => DevicesChanged?.Invoke(this, EventArgs.Empty);
    public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId) => DevicesChanged?.Invoke(this, EventArgs.Empty);
    public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }

    public List<AudioDeviceInfo> GetAllDevices(DataFlow flow = DataFlow.All)
    {
        var results = new List<AudioDeviceInfo>();

        string? defaultPlaybackId   = SafeGetDefaultId(DataFlow.Render, ERole.eMultimedia);
        string? defaultCommPlayId   = SafeGetDefaultId(DataFlow.Render, ERole.eCommunications);
        string? defaultRecordingId  = SafeGetDefaultId(DataFlow.Capture, ERole.eMultimedia);
        string? defaultCommRecordId = SafeGetDefaultId(DataFlow.Capture, ERole.eCommunications);

        var states = DeviceState.Active | DeviceState.Disabled | DeviceState.Unplugged;
        var devices = _enumerator.EnumerateAudioEndPoints(flow, states);

        foreach (var dev in devices)
        {
            try
            {
                var info = BuildDeviceInfo(dev,
                    defaultPlaybackId, defaultCommPlayId,
                    defaultRecordingId, defaultCommRecordId);
                results.Add(info);
            }
            catch
            {
                
            }
        }

        return results;
    }

    public List<AudioDeviceInfo> GetPlaybackDevices() => GetAllDevices(DataFlow.Render);
    public List<AudioDeviceInfo> GetRecordingDevices() => GetAllDevices(DataFlow.Capture);

    private AudioDeviceInfo BuildDeviceInfo(MMDevice dev,
        string? defPlayId, string? defCommPlayId,
        string? defRecId, string? defCommRecId)
    {
        float vol = 0;
        bool muted = false;
        try
        {
            if (dev.State == DeviceState.Active)
            {
                vol   = dev.AudioEndpointVolume.MasterVolumeLevelScalar;
                muted = dev.AudioEndpointVolume.Mute;
            }
        }
        catch { }

        bool isBt = IsBluetooth(dev);
        string deviceType = DetectDeviceType(dev, isBt);

        return new AudioDeviceInfo
        {
            Id              = dev.ID,
            Name            = dev.FriendlyName,
            FriendlyName    = dev.FriendlyName,
            Flow            = dev.DataFlow,
            State           = dev.State,
            Volume          = vol,
            IsMuted         = muted,
            IsBluetooth     = isBt,
            DeviceType      = deviceType,
            IsDefault       = dev.ID == defPlayId || dev.ID == defRecId,
            IsDefaultCommunication = dev.ID == defCommPlayId || dev.ID == defCommRecId,
            RawDevice       = dev,
        };
    }

    public void SetVolume(string deviceId, float volume)
    {
        using var dev = GetRawDevice(deviceId);
        if (dev?.State == DeviceState.Active)
            dev.AudioEndpointVolume.MasterVolumeLevelScalar = Math.Clamp(volume, 0f, 1f);
    }

    public void SetMute(string deviceId, bool mute)
    {
        using var dev = GetRawDevice(deviceId);
        if (dev?.State == DeviceState.Active)
            dev.AudioEndpointVolume.Mute = mute;
    }

    public void EnableDevice(string deviceId)
    {
        
        RunPnpCommand(deviceId, enable: true);
    }

    public void DisableDevice(string deviceId)
    {
        RunPnpCommand(deviceId, enable: false);
    }

    public void SetAsDefault(string deviceId, bool communicationsOnly = false)
    {
        if (communicationsOnly)
        {
            PolicyConfigClient.SetDefaultEndpoint(deviceId, ERole.eCommunications);
        }
        else
        {
            PolicyConfigClient.SetDefaultEndpointAllRoles(deviceId);
        }
    }

    public string? GetDefaultPlaybackDeviceId() => SafeGetDefaultId(DataFlow.Render, ERole.eMultimedia);
    public string? GetDefaultRecordingDeviceId() => SafeGetDefaultId(DataFlow.Capture, ERole.eMultimedia);

    private string? SafeGetDefaultId(DataFlow flow, ERole role)
    {
        try { return _enumerator.GetDefaultAudioEndpoint(flow, (NAudio.CoreAudioApi.Role)(int)role).ID; }
        catch { return null; }
    }

    private MMDevice? GetRawDevice(string id)
    {
        try { return _enumerator.GetDevice(id); }
        catch { return null; }
    }

    private static bool IsBluetooth(MMDevice dev)
    {
        try
        {
            
            var name = dev.FriendlyName.ToLower();
            
            return name.Contains("bluetooth") || name.Contains(" bt ") ||
                   name.Contains("headset") || name.Contains("airpod") ||
                   name.Contains("buds") || name.Contains("wf-") || name.Contains("wh-");
        }
        catch { return false; }
    }

    private static string DetectDeviceType(MMDevice dev, bool isBt)
    {
        if (isBt) return "Bluetooth";
        var name = dev.FriendlyName.ToLower();
        if (name.Contains("usb"))    return "USB";
        if (name.Contains("hdmi"))   return "HDMI";
        if (name.Contains("cable") || name.Contains("virtual")) return "Virtual";
        return "Onboard";
    }

    private static void RunPnpCommand(string deviceId, bool enable)
    {
        
        var action = enable ? "Enable-PnpDevice" : "Disable-PnpDevice";
        
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NonInteractive -Command \"Get-PnpDevice | Where-Object {{$_.InstanceId -like '*'}} | {action} -Confirm:$false\"",
            UseShellExecute = false,
            CreateNoWindow  = true
        };
    }

    public void Dispose()
    {
        try { _enumerator.UnregisterEndpointNotificationCallback(this); }
        catch { }
        _enumerator.Dispose();
    }
}
