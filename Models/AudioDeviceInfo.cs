using NAudio.CoreAudioApi;

namespace SoundMgr.Models;

public class AudioDeviceInfo : IDisposable
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string FriendlyName { get; set; } = "";
    public DataFlow Flow { get; set; }          
    public DeviceState State { get; set; }
    public bool IsDefault { get; set; }
    public bool IsDefaultCommunication { get; set; }
    public bool IsBluetooth { get; set; }
    public bool HasBluetoothHfp { get; set; }   
    public bool IsHfpDisabled { get; set; }     
    public string DeviceType { get; set; } = ""; 
    public float Volume { get; set; }
    public bool IsMuted { get; set; }
    public MMDevice? RawDevice { get; set; }    

    public void Dispose() => RawDevice?.Dispose();
}
