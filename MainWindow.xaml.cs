using Microsoft.Extensions.DependencyInjection;
using SoundMgr.Core;
using SoundMgr.Views;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace SoundMgr;

public partial class MainWindow : FluentWindow
{
    private bool _isDarkMode = true;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        
        var isAdmin = System.Security.Principal.WindowsIdentity.GetCurrent()
            .Groups?.Any(g => g.Value == "S-1-5-32-544") ?? false;
        AdminBadge.Text = isAdmin ? "● Administrator" : "○ Standard User";
        AdminBadge.Foreground = isAdmin
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(76, 175, 80))
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 152, 0));

        var watchdog = App.Services.GetRequiredService<DeviceWatchdog>();
        watchdog.Start();

        NavigateTo("Devices");

        _isDarkMode = ApplicationThemeManager.GetAppTheme() == ApplicationTheme.Dark;
        UpdateThemeLabel();
    }

    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioButton rb && rb.Tag is string tag)
            NavigateTo(tag);
    }

    private void NavigateTo(string page)
    {
        Page? content = page switch
        {
            "Devices"  => App.Services.GetRequiredService<DevicesPage>(),
            "Mixer"    => App.Services.GetRequiredService<MixerPage>(),
            "Virtual"  => App.Services.GetRequiredService<VirtualPage>(),
            "Profiles" => App.Services.GetRequiredService<ProfilesPage>(),
            _          => null
        };

        if (content is not null)
            ContentFrame.Navigate(content);
    }

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isDarkMode = !_isDarkMode;
        ApplicationThemeManager.Apply(_isDarkMode ? ApplicationTheme.Dark : ApplicationTheme.Light);
        UpdateThemeLabel();
    }

    private void UpdateThemeLabel()
    {
        if (_isDarkMode)
        {
            ThemeLabel.Text = "Dark Mode";
            ThemeIcon.Symbol = Wpf.Ui.Controls.SymbolRegular.WeatherMoon24;
        }
        else
        {
            ThemeLabel.Text = "Light Mode";
            ThemeIcon.Symbol = Wpf.Ui.Controls.SymbolRegular.WeatherSunny24;
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        
        Process.Start(new ProcessStartInfo
        {
            FileName = "ms-settings:sound",
            UseShellExecute = true
        });
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        
    }
}
