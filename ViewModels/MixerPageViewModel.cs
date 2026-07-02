using SoundMgr.Core;
using SoundMgr.Models;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;

namespace SoundMgr.ViewModels;

public class MixerPageViewModel : BaseViewModel
{
    private readonly AudioSessionService _sessionService;
    private DispatcherTimer? _peakTimer;

    public ObservableCollection<SessionViewModel> Sessions { get; } = [];

    private bool _isEmpty;
    public bool IsEmpty
    {
        get => _isEmpty;
        set => SetProperty(ref _isEmpty, value);
    }

    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;
        set
        {
            SetProperty(ref _searchText, value);
            FilterSessions();
        }
    }

    private ObservableCollection<SessionViewModel> _allSessions = [];

    public RelayCommand RefreshCommand { get; }

    public MixerPageViewModel(AudioSessionService sessionService)
    {
        _sessionService = sessionService;
        RefreshCommand  = new RelayCommand(Refresh);

        Refresh();
        StartPeakUpdates();
    }

    public void Refresh()
    {
        _allSessions.Clear();
        Sessions.Clear();

        var sessions = _sessionService.GetAllSessions();
        foreach (var s in sessions)
        {
            var vm = new SessionViewModel(s, _sessionService);
            _allSessions.Add(vm);
        }

        FilterSessions();
        IsEmpty = Sessions.Count == 0;
    }

    private void FilterSessions()
    {
        Sessions.Clear();
        var query = SearchText.ToLower();

        foreach (var s in _allSessions)
        {
            if (string.IsNullOrEmpty(query) ||
                s.DisplayName.ToLower().Contains(query) ||
                s.ProcessName.ToLower().Contains(query))
            {
                Sessions.Add(s);
            }
        }

        IsEmpty = Sessions.Count == 0;
    }

    private void StartPeakUpdates()
    {
        _peakTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _peakTimer.Tick += (_, _) => UpdatePeakValues();
        _peakTimer.Start();
    }

    private void UpdatePeakValues()
    {
        var current = _sessionService.GetAllSessions();
        foreach (var sessionVm in Sessions)
        {
            var live = current.FirstOrDefault(s => s.ProcessName.Equals(sessionVm.ProcessName, StringComparison.OrdinalIgnoreCase));
            if (live is not null)
                sessionVm.PeakValue = live.PeakValue;
        }
    }
}

public class SessionViewModel : BaseViewModel
{
    private readonly AudioSessionInfo _info;
    private readonly AudioSessionService _service;

    public int    ProcessId   => _info.ProcessId;
    public string ProcessName => _info.ProcessName;
    public string DisplayName => _info.DisplayName;
    public string DeviceName  => _info.DeviceName;

    private float _volume;
    public float Volume
    {
        get => _volume;
        set
        {
            if (SetProperty(ref _volume, value))
                _service.SetSessionVolume(_info.DeviceId, _info.ProcessId, value);
        }
    }

    private bool _isMuted;
    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (SetProperty(ref _isMuted, value))
                _service.SetSessionMute(_info.DeviceId, _info.ProcessId, value);
        }
    }

    private float _peakValue;
    public float PeakValue
    {
        get => _peakValue;
        set => SetProperty(ref _peakValue, value);
    }

    public int VolumePercent => (int)Math.Round(_volume * 100);

    public string AppIcon => GetAppIcon(ProcessName);

    public RelayCommand ToggleMuteCommand { get; }

    public SessionViewModel(AudioSessionInfo info, AudioSessionService service)
    {
        _info    = info;
        _service = service;

        _volume   = info.Volume;
        _isMuted  = info.IsMuted;
        _peakValue = info.PeakValue;

        ToggleMuteCommand = new RelayCommand(() => IsMuted = !IsMuted);
    }

    private static string GetAppIcon(string processName) => processName.ToLower() switch
    {
        "chrome"       => "🌐",
        "firefox"      => "🦊",
        "msedge"       => "🔷",
        "spotify"      => "🎵",
        "discord"      => "💬",
        "teams"        => "📋",
        "zoom"         => "📹",
        "slack"        => "💼",
        "vlc"          => "🎬",
        "obs64"        => "📡",
        "steamwebhelper" => "🎮",
        _              => "🔊"
    };
}
