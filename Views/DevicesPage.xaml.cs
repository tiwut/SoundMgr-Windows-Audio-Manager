using Microsoft.Extensions.DependencyInjection;
using SoundMgr.ViewModels;
using System.Windows.Controls;

namespace SoundMgr.Views;

public partial class DevicesPage : Page
{
    public DevicesPage()
    {
        InitializeComponent();
        DataContext = App.Services.GetRequiredService<DevicesPageViewModel>();
    }
}
