using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace SoundMgr.Core;

public class VirtualDeviceService
{
    private readonly AudioDeviceService _deviceService;

    private static readonly string[] VirtualDevicePatterns =
    [
        "CABLE",      
        "VoiceMeeter",
        "Virtual",    
        "BlackHole",  
        "Null",       
        "WASAPI",     
        "VAC",        
    ];

    public VirtualDeviceService(AudioDeviceService deviceService)
    {
        _deviceService = deviceService;
    }

    public bool IsVbCableInstalled()
    {
        return GetVirtualDevices().Any(d => 
            d.Name.Contains("CABLE", StringComparison.OrdinalIgnoreCase));
    }

    public List<VirtualDeviceEntry> GetVirtualDevices()
    {
        var all     = _deviceService.GetAllDevices();
        var results = new List<VirtualDeviceEntry>();

        foreach (var device in all)
        {
            var isVirtual = VirtualDevicePatterns.Any(p =>
                device.FriendlyName.Contains(p, StringComparison.OrdinalIgnoreCase));

            if (isVirtual || device.DeviceType == "Virtual")
            {
                results.Add(new VirtualDeviceEntry
                {
                    DeviceId    = device.Id,
                    Name        = device.FriendlyName,
                    Flow        = device.Flow == NAudio.CoreAudioApi.DataFlow.Render ? "Output" : "Input",
                    IsActive    = device.State == DeviceState.Active,
                    VendorType  = DetectVendor(device.FriendlyName),
                });
            }
        }

        return results;
    }

    public VbCableStatus GetVbCableStatus()
    {
        var devices = GetVirtualDevices()
            .Where(d => d.VendorType == "VB-Cable")
            .ToList();

        return new VbCableStatus
        {
            IsInstalled    = devices.Count > 0,
            InputDevices   = devices.Where(d => d.Flow == "Input").ToList(),
            OutputDevices  = devices.Where(d => d.Flow == "Output").ToList(),
            DownloadUrl    = "https://vb-audio.com/Cable/",
        };
    }

    public static string GetRoutingGuide(string appName, string virtualDeviceName) =>
        $"""
        To route {appName} through {virtualDeviceName}:

        1. Open {appName}'s audio settings
        2. Set the output device to "{virtualDeviceName} Input" 
        3. In SoundMgr Mixer, confirm {appName} appears on the virtual device
        4. Set "{virtualDeviceName} Output" as input to your recording software (OBS, Audacity, etc.)

        For system-wide routing:
        • Set {virtualDeviceName} Input as your Windows Default Playback device
        • This routes ALL system audio through the virtual cable
        """;

    private static string DetectVendor(string name)
    {
        if (name.Contains("CABLE", StringComparison.OrdinalIgnoreCase))   return "VB-Cable";
        if (name.Contains("VoiceMeeter", StringComparison.OrdinalIgnoreCase)) return "VoiceMeeter";
        if (name.Contains("VAC", StringComparison.OrdinalIgnoreCase))     return "Virtual Audio Cable";
        return "Virtual";
    }
}

public record VirtualDeviceEntry
{
    public string DeviceId    { get; init; } = "";
    public string Name        { get; init; } = "";
    public string Flow        { get; init; } = "";  
    public bool   IsActive    { get; init; }
    public string VendorType  { get; init; } = "";
}

public record VbCableStatus
{
    public bool IsInstalled { get; init; }
    public List<VirtualDeviceEntry> InputDevices  { get; init; } = [];
    public List<VirtualDeviceEntry> OutputDevices { get; init; } = [];
    public string DownloadUrl { get; init; } = "";
}
