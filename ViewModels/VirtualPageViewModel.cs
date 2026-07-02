using SoundMgr.Core;
using System.Collections.ObjectModel;
using System.Diagnostics;

namespace SoundMgr.ViewModels;

public class VirtualPageViewModel : BaseViewModel
{
    private readonly VirtualDeviceService _virtualService;

    public ObservableCollection<VirtualDeviceEntryViewModel> VirtualDevices { get; } = [];

    private bool _isVbCableInstalled;
    public bool IsVbCableInstalled
    {
        get => _isVbCableInstalled;
        set => SetProperty(ref _isVbCableInstalled, value);
    }

    private string _downloadUrl = "https://vb-audio.com/Cable/";
    public string DownloadUrl => _downloadUrl;

    private string _selectedApp = "";
    public string SelectedApp
    {
        get => _selectedApp;
        set
        {
            SetProperty(ref _selectedApp, value);
            UpdateRoutingGuide();
        }
    }

    private string _selectedVirtualDevice = "";
    public string SelectedVirtualDevice
    {
        get => _selectedVirtualDevice;
        set
        {
            SetProperty(ref _selectedVirtualDevice, value);
            UpdateRoutingGuide();
        }
    }

    private string _routingGuide = "";
    public string RoutingGuide
    {
        get => _routingGuide;
        set
        {
            if (SetProperty(ref _routingGuide, value))
                OnPropertyChanged(nameof(HasRoutingGuide));
        }
    }

    public bool HasRoutingGuide => !string.IsNullOrWhiteSpace(RoutingGuide);

    public RelayCommand RefreshCommand      { get; }
    public RelayCommand OpenDownloadCommand { get; }
    public RelayCommand OpenVbCableSite     { get; }

    public VirtualPageViewModel(VirtualDeviceService virtualService)
    {
        _virtualService = virtualService;

        RefreshCommand      = new RelayCommand(Refresh);
        OpenDownloadCommand = new RelayCommand(() => OpenUrl(_downloadUrl));
        OpenVbCableSite     = new RelayCommand(() => OpenUrl("https://vb-audio.com/Cable/"));

        Refresh();
    }

    public void Refresh()
    {
        VirtualDevices.Clear();
        var status = _virtualService.GetVbCableStatus();
        IsVbCableInstalled = status.IsInstalled;
        _downloadUrl       = status.DownloadUrl;

        var all = _virtualService.GetVirtualDevices();
        foreach (var d in all)
            VirtualDevices.Add(new VirtualDeviceEntryViewModel(d));
    }

    private void UpdateRoutingGuide()
    {
        if (!string.IsNullOrEmpty(SelectedApp) && !string.IsNullOrEmpty(SelectedVirtualDevice))
            RoutingGuide = VirtualDeviceService.GetRoutingGuide(SelectedApp, SelectedVirtualDevice);
        else
            RoutingGuide = "";
    }

    private static void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
    }
}

public class VirtualDeviceEntryViewModel : BaseViewModel
{
    public string DeviceId   { get; }
    public string Name       { get; }
    public string Flow       { get; }
    public bool   IsActive   { get; }
    public string VendorType { get; }
    public string FlowIcon   => Flow == "Input" ? "🎤" : "🔊";
    public string StatusText => IsActive ? "Active" : "Inactive";

    public VirtualDeviceEntryViewModel(VirtualDeviceEntry entry)
    {
        DeviceId   = entry.DeviceId;
        Name       = entry.Name;
        Flow       = entry.Flow;
        IsActive   = entry.IsActive;
        VendorType = entry.VendorType;
    }
}
