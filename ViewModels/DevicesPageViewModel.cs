using NAudio.CoreAudioApi;
using SoundMgr.Core;
using SoundMgr.Models;
using System.Collections.ObjectModel;
using System.Windows;

namespace SoundMgr.ViewModels;

public class DevicesPageViewModel : BaseViewModel
{
    private readonly AudioDeviceService _audioService;
    private readonly BluetoothProfileService _btService;
    private readonly DeviceWatchdog _watchdog;

    public ObservableCollection<DeviceViewModel> PlaybackDevices { get; } = [];
    public ObservableCollection<DeviceViewModel> RecordingDevices { get; } = [];

    private string _statusMessage = "";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private bool _hasStatusMessage;
    public bool HasStatusMessage
    {
        get => _hasStatusMessage;
        set => SetProperty(ref _hasStatusMessage, value);
    }

    public RelayCommand RefreshCommand { get; }

    public DevicesPageViewModel(
        AudioDeviceService audioService,
        BluetoothProfileService btService,
        DeviceWatchdog watchdog)
    {
        _audioService = audioService;
        _btService    = btService;
        _watchdog     = watchdog;

        RefreshCommand = new RelayCommand(Refresh);

        _audioService.DevicesChanged += (_, _) => Application.Current.Dispatcher.Invoke(Refresh);
        _watchdog.WatchdogAlert += (_, msg) => Application.Current.Dispatcher.Invoke(() => ShowStatus(msg));

        Refresh();
    }

    public void Refresh()
    {
        var btDevices = _btService.GetBluetoothAudioDevices();

        PlaybackDevices.Clear();
        RecordingDevices.Clear();

        var playback  = _audioService.GetPlaybackDevices();
        var recording = _audioService.GetRecordingDevices();

        foreach (var d in playback)
        {
            
            var btInfo = btDevices.FirstOrDefault(b =>
                d.FriendlyName.Contains(b.Name, StringComparison.OrdinalIgnoreCase));

            var vm = new DeviceViewModel(d, _audioService, _watchdog)
            {
                HasBluetoothHfp  = btInfo is not null,
                IsHfpEnabled     = btInfo?.IsHfpEnabled ?? false,
                BtHfpInstanceId  = btInfo?.HfpInstanceId ?? "",
            };
            vm.HfpToggleRequested += OnHfpToggle;
            PlaybackDevices.Add(vm);
        }

        foreach (var d in recording)
        {
            var vm = new DeviceViewModel(d, _audioService, _watchdog);
            RecordingDevices.Add(vm);
        }
    }

    private void OnHfpToggle(object? sender, (string HfpId, bool Enable) e)
    {
        bool success = e.Enable
            ? _btService.EnableHfp(e.HfpId)
            : _btService.DisableHfp(e.HfpId);

        string msg = success
            ? (e.Enable ? "🎤 Hands-Free mic enabled (A2DP → HFP). Audio quality reduced to 8kHz."
                        : "🎵 Headphone mode active — HFP disabled. High-quality A2DP audio restored!")
            : "❌ Failed to toggle HFP — check admin privileges.";

        ShowStatus(msg);
        Refresh(); 
    }

    private void ShowStatus(string msg)
    {
        StatusMessage    = msg;
        HasStatusMessage = true;

        Task.Delay(6000).ContinueWith(_ =>
        {
            Application.Current?.Dispatcher.Invoke(() => HasStatusMessage = false);
        });
    }
}

public class DeviceViewModel : BaseViewModel
{
    private readonly AudioDeviceInfo _info;
    private readonly AudioDeviceService _service;
    private readonly DeviceWatchdog _watchdog;

    public string Id          => _info.Id;
    public string Name        => _info.FriendlyName;
    public string DeviceType  => _info.DeviceType;
    public bool   IsActive    => _info.State == DeviceState.Active;
    public bool   IsDisabled  => _info.State == DeviceState.Disabled;
    public bool   IsBluetooth => _info.IsBluetooth;

    private bool _isDefault;
    public bool IsDefault
    {
        get => _isDefault;
        set
        {
            if (SetProperty(ref _isDefault, value) && value)
                _service.SetAsDefault(Id);
        }
    }

    private bool _isDefaultComm;
    public bool IsDefaultComm
    {
        get => _isDefaultComm;
        set
        {
            if (SetProperty(ref _isDefaultComm, value) && value)
                _service.SetAsDefault(Id, communicationsOnly: true);
        }
    }

    private float _volume;
    public float Volume
    {
        get => _volume;
        set
        {
            if (SetProperty(ref _volume, value))
                _service.SetVolume(Id, value);
        }
    }

    private bool _isMuted;
    public bool IsMuted
    {
        get => _isMuted;
        set
        {
            if (SetProperty(ref _isMuted, value))
                _service.SetMute(Id, value);
        }
    }

    public bool HasBluetoothHfp { get; set; }
    public string BtHfpInstanceId { get; set; } = "";

    private bool _isHfpEnabled;
    public bool IsHfpEnabled
    {
        get => _isHfpEnabled;
        set
        {
            if (SetProperty(ref _isHfpEnabled, value))
            {
                OnPropertyChanged(nameof(IsHfpDisabled));
                OnPropertyChanged(nameof(QualityLabel));
            }
        }
    }

    public bool IsHfpDisabled => !IsHfpEnabled;

    private bool _isGuarded;
    public bool IsGuarded
    {
        get => _isGuarded;
        set
        {
            if (SetProperty(ref _isGuarded, value))
            {
                if (value)
                    _watchdog.SetGuardedPlaybackDevice(Id);
                else
                    _watchdog.SetGuardedPlaybackDevice(null);
            }
        }
    }

    public string StateLabel => _info.State switch
    {
        DeviceState.Active     => "Active",
        DeviceState.Disabled   => "Disabled",
        DeviceState.Unplugged  => "Unplugged",
        DeviceState.NotPresent => "Not Present",
        _ => "Unknown"
    };

    public string DeviceTypeIcon => DeviceType switch
    {
        "Bluetooth" => "🎧",
        "USB"       => "🔌",
        "HDMI"      => "📺",
        "Virtual"   => "💻",
        _           => "🔊"
    };

    public string QualityLabel => (IsBluetooth && HasBluetoothHfp)
        ? (IsHfpEnabled ? "📞 HFP (8kHz mono)" : "🎵 A2DP (High Quality)")
        : "";

    public event EventHandler<(string HfpId, bool Enable)>? HfpToggleRequested;

    public RelayCommand ToggleHfpCommand   { get; }
    public RelayCommand ToggleGuardCommand { get; }
    public RelayCommand ToggleMuteCommand  { get; }
    public RelayCommand SetDefaultCommand  { get; }
    public RelayCommand SetDefaultCommCommand { get; }

    public DeviceViewModel(AudioDeviceInfo info, AudioDeviceService service, DeviceWatchdog watchdog)
    {
        _info    = info;
        _service = service;
        _watchdog = watchdog;

        _isDefault     = info.IsDefault;
        _isDefaultComm = info.IsDefaultCommunication;
        _volume        = info.Volume;
        _isMuted       = info.IsMuted;

        ToggleHfpCommand = new RelayCommand(() =>
        {
            HfpToggleRequested?.Invoke(this, (BtHfpInstanceId, !IsHfpEnabled));
        }, () => HasBluetoothHfp && !string.IsNullOrEmpty(BtHfpInstanceId));

        ToggleGuardCommand = new RelayCommand(() => IsGuarded = !IsGuarded);
        ToggleMuteCommand  = new RelayCommand(() => IsMuted = !IsMuted);

        SetDefaultCommand = new RelayCommand(() => _service.SetAsDefault(Id), () => !IsDefault);
        SetDefaultCommCommand = new RelayCommand(() => _service.SetAsDefault(Id, communicationsOnly: true), () => !IsDefaultComm);
    }
}
