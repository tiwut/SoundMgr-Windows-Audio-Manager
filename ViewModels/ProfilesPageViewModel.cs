using SoundMgr.Core;
using SoundMgr.Models;
using System.Collections.ObjectModel;
using System.Windows;

namespace SoundMgr.ViewModels;

public class ProfilesPageViewModel : BaseViewModel
{
    private readonly ProfileService _profileService;
    private readonly AudioDeviceService _audioService;
    private readonly AudioSessionService _sessionService;

    public ObservableCollection<ProfileViewModel> Profiles { get; } = [];

    private string _newProfileName = "";
    public string NewProfileName
    {
        get => _newProfileName;
        set => SetProperty(ref _newProfileName, value);
    }

    private string _newProfileEmoji = "🎵";
    public string NewProfileEmoji
    {
        get => _newProfileEmoji;
        set => SetProperty(ref _newProfileEmoji, value);
    }

    private string _statusMessage = "";
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    private bool _hasStatus;
    public bool HasStatus
    {
        get => _hasStatus;
        set => SetProperty(ref _hasStatus, value);
    }

    public RelayCommand SaveCurrentCommand { get; }

    public ProfilesPageViewModel(
        ProfileService profileService,
        AudioDeviceService audioService,
        AudioSessionService sessionService)
    {
        _profileService  = profileService;
        _audioService    = audioService;
        _sessionService  = sessionService;

        SaveCurrentCommand = new RelayCommand(SaveCurrentState,
            () => !string.IsNullOrWhiteSpace(NewProfileName));

        _profileService.ProfilesChanged += (_, _) => Application.Current.Dispatcher.Invoke(LoadProfiles);
        LoadProfiles();
    }

    private void LoadProfiles()
    {
        Profiles.Clear();
        foreach (var p in _profileService.Profiles)
        {
            var vm = new ProfileViewModel(p);
            vm.ApplyRequested  += OnApplyProfile;
            vm.DeleteRequested += OnDeleteProfile;
            Profiles.Add(vm);
        }
    }

    private void SaveCurrentState()
    {
        var profile = _profileService.SnapshotCurrentState(
            NewProfileName, NewProfileEmoji);

        _profileService.AddOrUpdate(profile);
        NewProfileName  = "";
        ShowStatus($"✅ Profile '{profile.Name}' saved!");
    }

    private void OnApplyProfile(object? sender, AudioProfile profile)
    {
        _profileService.ApplyProfile(profile);
        ShowStatus($"✅ Profile '{profile.Name}' applied!");
    }

    private void OnDeleteProfile(object? sender, string id)
    {
        _profileService.Delete(id);
        ShowStatus("🗑️ Profile deleted.");
    }

    private void ShowStatus(string msg)
    {
        StatusMessage = msg;
        HasStatus     = true;
        Task.Delay(4000).ContinueWith(_ =>
        {
            Application.Current?.Dispatcher.Invoke(() => HasStatus = false);
        });
    }
}

public class ProfileViewModel : BaseViewModel
{
    private readonly AudioProfile _profile;

    public string Id          => _profile.Id;
    public string Name        => _profile.Name;
    public string Description => _profile.Description;
    public string Emoji       => _profile.Emoji;
    public string LastApplied => _profile.LastApplied == default
        ? "Never applied"
        : $"Last applied {_profile.LastApplied:MMM d, h:mm tt}";
    public bool HasDisableHfp => _profile.DisableBluetoothHfp;
    public int AppCount       => _profile.AppVolumes.Count;

    public event EventHandler<AudioProfile>? ApplyRequested;
    public event EventHandler<string>? DeleteRequested;

    public RelayCommand ApplyCommand  { get; }
    public RelayCommand DeleteCommand { get; }

    public ProfileViewModel(AudioProfile profile)
    {
        _profile = profile;
        ApplyCommand  = new RelayCommand(() => ApplyRequested?.Invoke(this, _profile));
        DeleteCommand = new RelayCommand(() => DeleteRequested?.Invoke(this, Id));
    }
}
