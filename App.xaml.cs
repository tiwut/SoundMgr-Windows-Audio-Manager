using Microsoft.Extensions.DependencyInjection;
using SoundMgr.Core;
using SoundMgr.ViewModels;
using SoundMgr.Views;
using System.Windows;
using Wpf.Ui.Appearance;

namespace SoundMgr;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplicationThemeManager.ApplySystemTheme();

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        var mainWindow = Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        
        services.AddSingleton<AudioDeviceService>();
        services.AddSingleton<AudioSessionService>();
        services.AddSingleton<BluetoothProfileService>();
        services.AddSingleton<ProfileService>();
        services.AddSingleton<VirtualDeviceService>();
        services.AddSingleton<DeviceWatchdog>();

        services.AddTransient<DevicesPageViewModel>();
        services.AddTransient<MixerPageViewModel>();
        services.AddTransient<ProfilesPageViewModel>();
        services.AddTransient<VirtualPageViewModel>();

        services.AddSingleton<MainWindow>();
        services.AddTransient<DevicesPage>();
        services.AddTransient<MixerPage>();
        services.AddTransient<ProfilesPage>();
        services.AddTransient<VirtualPage>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        
        var watchdog = Services.GetService<DeviceWatchdog>();
        watchdog?.Stop();
        base.OnExit(e);
    }
}
