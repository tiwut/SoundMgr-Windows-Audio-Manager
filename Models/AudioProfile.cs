namespace SoundMgr.Models;

public class AudioProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "New Profile";
    public string Description { get; set; } = "";
    public string Emoji { get; set; } = "🎵";

    public string? DefaultPlaybackDeviceId { get; set; }

    public string? DefaultCommPlaybackDeviceId { get; set; }

    public string? DefaultRecordingDeviceId { get; set; }

    public string? DefaultCommRecordingDeviceId { get; set; }

    public bool DisableBluetoothHfp { get; set; }

    public Dictionary<string, float> AppVolumes { get; set; } = [];

    public Dictionary<string, bool> AppMutes { get; set; } = [];

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime LastApplied { get; set; }
}
