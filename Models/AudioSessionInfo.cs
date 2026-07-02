namespace SoundMgr.Models;

public class AudioSessionInfo
{
    public string SessionId { get; set; } = "";
    public int ProcessId { get; set; }
    public string ProcessName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string IconPath { get; set; } = "";
    public float Volume { get; set; }           
    public bool IsMuted { get; set; }
    public float PeakValue { get; set; }        
    public string DeviceId { get; set; } = "";  
    public string DeviceName { get; set; } = "";
}
