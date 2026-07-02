using Newtonsoft.Json;
using SoundMgr.Models;
using System.IO;

namespace SoundMgr.Core;

public class ProfileService
{
    private readonly string _profilesPath;
    private List<AudioProfile> _profiles = [];

    private readonly AudioDeviceService _audioService;
    private readonly AudioSessionService _sessionService;
    private readonly BluetoothProfileService _btService;
    private readonly DeviceWatchdog _watchdog;

    public event EventHandler? ProfilesChanged;

    public ProfileService(
        AudioDeviceService audioService,
        AudioSessionService sessionService,
        BluetoothProfileService btService,
        DeviceWatchdog watchdog)
    {
        _audioService   = audioService;
        _sessionService = sessionService;
        _btService      = btService;
        _watchdog       = watchdog;

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var dir     = Path.Combine(appData, "SoundMgr");
        Directory.CreateDirectory(dir);
        _profilesPath = Path.Combine(dir, "profiles.json");
        Load();
    }

    public IReadOnlyList<AudioProfile> Profiles => _profiles.AsReadOnly();

    public void AddOrUpdate(AudioProfile profile)
    {
        var existing = _profiles.FindIndex(p => p.Id == profile.Id);
        if (existing >= 0)
            _profiles[existing] = profile;
        else
            _profiles.Add(profile);

        Save();
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Delete(string id)
    {
        _profiles.RemoveAll(p => p.Id == id);
        Save();
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public AudioProfile? GetById(string id) => _profiles.FirstOrDefault(p => p.Id == id);

    public AudioProfile SnapshotCurrentState(string name, string emoji)
    {
        var profile = new AudioProfile
        {
            Name                    = name,
            Emoji                   = emoji,
            DefaultPlaybackDeviceId  = _audioService.GetDefaultPlaybackDeviceId(),
            DefaultRecordingDeviceId = _audioService.GetDefaultRecordingDeviceId(),
        };

        var btDevices = _btService.GetBluetoothAudioDevices();
        profile.DisableBluetoothHfp = btDevices.Any(d => !d.IsHfpEnabled);

        var sessions = _sessionService.GetAllSessions();
        foreach (var s in sessions)
        {
            profile.AppVolumes[s.ProcessName] = s.Volume;
            profile.AppMutes[s.ProcessName] = s.IsMuted;
        }

        return profile;
    }

    public void ApplyProfile(AudioProfile profile)
    {
        
        if (!string.IsNullOrEmpty(profile.DefaultPlaybackDeviceId))
            _audioService.SetAsDefault(profile.DefaultPlaybackDeviceId);

        if (!string.IsNullOrEmpty(profile.DefaultRecordingDeviceId))
            _audioService.SetAsDefault(profile.DefaultRecordingDeviceId);

        foreach (var (processName, volume) in profile.AppVolumes)
            _sessionService.SetVolumeByProcessName(processName, volume);

        foreach (var (processName, isMuted) in profile.AppMutes)
            _sessionService.SetMuteByProcessName(processName, isMuted);

        try
        {
            var btDevices = _btService.GetBluetoothAudioDevices();
            foreach (var dev in btDevices)
            {
                if (profile.DisableBluetoothHfp)
                {
                    if (dev.IsHfpEnabled)
                        _btService.DisableHfp(dev.HfpInstanceId);

                    _watchdog.TrackHfpState(dev.Name, shouldBeDisabled: true);
                }
                else
                {
                    if (!dev.IsHfpEnabled)
                        _btService.EnableHfp(dev.HfpInstanceId);

                    _watchdog.TrackHfpState(dev.Name, shouldBeDisabled: false);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileService] HFP application failed: {ex.Message}");
        }

        profile.LastApplied = DateTime.Now;
        AddOrUpdate(profile);
    }

    private void Load()
    {
        try
        {
            if (File.Exists(_profilesPath))
            {
                var json = File.ReadAllText(_profilesPath);
                _profiles = JsonConvert.DeserializeObject<List<AudioProfile>>(json) ?? [];
            }
            else
            {
                
                _profiles = CreateDefaultProfiles();
                Save();
            }
        }
        catch
        {
            _profiles = CreateDefaultProfiles();
        }
    }

    private void Save()
    {
        try
        {
            var json = JsonConvert.SerializeObject(_profiles, Formatting.Indented);
            File.WriteAllText(_profilesPath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[ProfileService] Save error: {ex.Message}");
        }
    }

    private static List<AudioProfile> CreateDefaultProfiles()
    {
        return
        [
            new AudioProfile
            {
                Name = "Gaming",
                Emoji = "🎮",
                Description = "Optimized for gaming — high-quality audio, disable BT mic",
                DisableBluetoothHfp = true,
            },
            new AudioProfile
            {
                Name = "Video Call",
                Emoji = "📹",
                Description = "Enable headset mic for calls",
                DisableBluetoothHfp = false,
            },
            new AudioProfile
            {
                Name = "Music",
                Emoji = "🎵",
                Description = "High-quality stereo audio for music listening",
                DisableBluetoothHfp = true,
            },
            new AudioProfile
            {
                Name = "Streaming",
                Emoji = "📡",
                Description = "OBS/streaming setup — monitor audio",
                DisableBluetoothHfp = true,
            }
        ];
    }
}
