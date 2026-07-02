using NAudio.CoreAudioApi;
using SoundMgr.Models;
using System.Diagnostics;

namespace SoundMgr.Core;

public class AudioSessionService : IDisposable
{
    private readonly AudioDeviceService _deviceService;
    private readonly MMDeviceEnumerator _enumerator;

    public AudioSessionService(AudioDeviceService deviceService)
    {
        _deviceService = deviceService;
        _enumerator    = new MMDeviceEnumerator();
    }

    public List<AudioSessionInfo> GetAllSessions()
    {
        var sessions = new List<AudioSessionInfo>();

        try
        {
            
            var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            foreach (var device in devices)
            {
                try
                {
                    sessions.AddRange(GetSessionsForDevice(device));
                }
                catch {  }
            }

            var captureDevices = _enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            foreach (var device in captureDevices)
            {
                try
                {
                    sessions.AddRange(GetSessionsForDevice(device));
                }
                catch { }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Sessions] GetAllSessions error: {ex.Message}");
        }

        return sessions
            .GroupBy(s => s.ProcessName)
            .Select(g => g.OrderByDescending(s => s.Volume).First())
            .Where(s => s.ProcessId > 0 && !string.IsNullOrEmpty(s.ProcessName))
            .OrderByDescending(s => s.PeakValue)
            .ThenBy(s => s.DisplayName)
            .ToList();
    }

    private List<AudioSessionInfo> GetSessionsForDevice(MMDevice device)
    {
        var results = new List<AudioSessionInfo>();
        var sessionMgr = device.AudioSessionManager;
        var sessions   = sessionMgr.Sessions;

        for (int i = 0; i < sessions.Count; i++)
        {
            var session = sessions[i];
            try
            {
                
                int pid = (int)session.GetProcessID;
                if (pid == 0) continue; 

                string processName = GetProcessName(pid);
                string displayName = GetDisplayName(session, processName);

                var info = new AudioSessionInfo
                {
                    SessionId   = session.GetSessionIdentifier,
                    ProcessId   = pid,
                    ProcessName = processName,
                    DisplayName = displayName,
                    Volume      = session.SimpleAudioVolume.Volume,
                    IsMuted     = session.SimpleAudioVolume.Mute,
                    PeakValue   = session.AudioMeterInformation.MasterPeakValue,
                    DeviceId    = device.ID,
                    DeviceName  = device.FriendlyName,
                };
                results.Add(info);
            }
            catch {  }
        }
        return results;
    }

    public void SetSessionVolume(string deviceId, int processId, float volume)
    {
        ApplyToSession(deviceId, processId, session =>
        {
            session.SimpleAudioVolume.Volume = Math.Clamp(volume, 0f, 1f);
        });
    }

    public void SetSessionMute(string deviceId, int processId, bool mute)
    {
        ApplyToSession(deviceId, processId, session =>
        {
            session.SimpleAudioVolume.Mute = mute;
        });
    }

    public void SetVolumeByProcessName(string processName, float volume)
    {
        try
        {
            var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active);
            foreach (var device in devices)
            {
                var mgr = device.AudioSessionManager;
                for (int i = 0; i < mgr.Sessions.Count; i++)
                {
                    var s = mgr.Sessions[i];
                    try
                    {
                        if (GetProcessName((int)s.GetProcessID)
                            .Equals(processName, StringComparison.OrdinalIgnoreCase))
                        {
                            s.SimpleAudioVolume.Volume = Math.Clamp(volume, 0f, 1f);
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    public void SetMuteByProcessName(string processName, bool mute)
    {
        try
        {
            var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.All, DeviceState.Active);
            foreach (var device in devices)
            {
                var mgr = device.AudioSessionManager;
                for (int i = 0; i < mgr.Sessions.Count; i++)
                {
                    var s = mgr.Sessions[i];
                    try
                    {
                        if (GetProcessName((int)s.GetProcessID)
                            .Equals(processName, StringComparison.OrdinalIgnoreCase))
                        {
                            s.SimpleAudioVolume.Mute = mute;
                        }
                    }
                    catch { }
                }
            }
        }
        catch { }
    }

    private void ApplyToSession(string deviceId, int processId, Action<AudioSessionControl> action)
    {
        try
        {
            using var device = _enumerator.GetDevice(deviceId);
            var mgr      = device.AudioSessionManager;
            var sessions = mgr.Sessions;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if ((int)s.GetProcessID == processId)
                    action(s);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Sessions] ApplyToSession error: {ex.Message}");
        }
    }

    private static string GetProcessName(int pid)
    {
        try { return Process.GetProcessById(pid).ProcessName; }
        catch { return $"PID:{pid}"; }
    }

    private static string GetDisplayName(AudioSessionControl session, string fallback)
    {
        try
        {
            var dn = session.DisplayName;
            if (!string.IsNullOrWhiteSpace(dn)) return dn;
        }
        catch { }
        return FriendlyProcessName(fallback);
    }

    private static string FriendlyProcessName(string name)
    {
        
        return name.ToLower() switch
        {
            "chrome"       => "Google Chrome",
            "firefox"      => "Mozilla Firefox",
            "msedge"       => "Microsoft Edge",
            "spotify"      => "Spotify",
            "discord"      => "Discord",
            "teams"        => "Microsoft Teams",
            "slack"        => "Slack",
            "zoom"         => "Zoom",
            "vlc"          => "VLC Media Player",
            "mpc-hc64"     => "MPC-HC",
            "mpc-be64"     => "MPC-BE",
            "obs64"        => "OBS Studio",
            "steamwebhelper" => "Steam",
            _              => System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name)
        };
    }

    public void Dispose() => _enumerator.Dispose();
}
