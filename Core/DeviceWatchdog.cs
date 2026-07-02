using NAudio.CoreAudioApi;
using System.Diagnostics;

namespace SoundMgr.Core;

public class DeviceWatchdog : IDisposable
{
    private readonly AudioDeviceService _audioService;
    private readonly BluetoothProfileService _btService;
    private System.Threading.Timer? _timer;
    private bool _running;

    private string? _guardedPlaybackDeviceId;
    private string? _guardedRecordingDeviceId;
    private readonly Dictionary<string, bool> _hfpStates = new(); 

    public event EventHandler<string>? WatchdogAlert;

    public DeviceWatchdog(AudioDeviceService audioService, BluetoothProfileService btService)
    {
        _audioService = audioService;
        _btService    = btService;
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        
        _timer = new System.Threading.Timer(OnTick, null, 5000, 5000);
        Debug.WriteLine("[Watchdog] Started");
    }

    public void Stop()
    {
        _running = false;
        _timer?.Dispose();
        _timer = null;
        Debug.WriteLine("[Watchdog] Stopped");
    }

    public void SetGuardedPlaybackDevice(string? deviceId)
    {
        _guardedPlaybackDeviceId = deviceId;
        Debug.WriteLine($"[Watchdog] Guarding playback device: {deviceId}");
    }

    public void SetGuardedRecordingDevice(string? deviceId)
    {
        _guardedRecordingDeviceId = deviceId;
        Debug.WriteLine($"[Watchdog] Guarding recording device: {deviceId}");
    }

    public void TrackHfpState(string btDeviceName, bool shouldBeDisabled)
    {
        _hfpStates[btDeviceName] = shouldBeDisabled;
    }

    private void OnTick(object? state)
    {
        if (!_running) return;

        try
        {
            CheckDefaultDeviceGuard();
            CheckOutputDeviceSanity();
            CheckBluetoothHfpState();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Watchdog] Tick error: {ex.Message}");
        }
    }

    private void CheckDefaultDeviceGuard()
    {
        
        if (!string.IsNullOrEmpty(_guardedPlaybackDeviceId))
        {
            var currentDefault = _audioService.GetDefaultPlaybackDeviceId();
            if (currentDefault != _guardedPlaybackDeviceId)
            {
                Debug.WriteLine("[Watchdog] Default playback device changed! Restoring...");
                _audioService.SetAsDefault(_guardedPlaybackDeviceId);
                WatchdogAlert?.Invoke(this, "⚠️ Default playback device was changed — restored to your preferred device.");
            }
        }

        if (!string.IsNullOrEmpty(_guardedRecordingDeviceId))
        {
            var currentDefault = _audioService.GetDefaultRecordingDeviceId();
            if (currentDefault != _guardedRecordingDeviceId)
            {
                Debug.WriteLine("[Watchdog] Default recording device changed! Restoring...");
                _audioService.SetAsDefault(_guardedRecordingDeviceId);
                WatchdogAlert?.Invoke(this, "⚠️ Default recording device was changed — restored to your preferred device.");
            }
        }
    }

    private void CheckOutputDeviceSanity()
    {
        
        var playback = _audioService.GetPlaybackDevices();
        var active   = playback.Count(d => d.State == DeviceState.Active);

        if (active == 0)
        {
            WatchdogAlert?.Invoke(this, "🔇 No active playback devices found! Check your audio connections.");
        }
    }

    private void CheckBluetoothHfpState()
    {
        if (_hfpStates.Count == 0) return;

        var btDevices = _btService.GetBluetoothAudioDevices();
        foreach (var dev in btDevices)
        {
            if (_hfpStates.TryGetValue(dev.Name, out bool shouldBeDisabled))
            {
                
                if (shouldBeDisabled && dev.IsHfpEnabled)
                {
                    Debug.WriteLine($"[Watchdog] Enforcing HFP disable for {dev.Name}");
                    _btService.DisableHfp(dev.HfpInstanceId);
                    WatchdogAlert?.Invoke(this, $"⚠️ Enforced Headphone Mode for {dev.Name} (disabled microphone/HFP to restore A2DP quality).");
                }
                
                else if (!shouldBeDisabled && !dev.IsHfpEnabled)
                {
                    Debug.WriteLine($"[Watchdog] Enforcing HFP enable for {dev.Name}");
                    _btService.EnableHfp(dev.HfpInstanceId);
                    WatchdogAlert?.Invoke(this, $"⚠️ Enforced Headset Mode for {dev.Name} (enabled microphone/HFP).");
                }
            }
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
