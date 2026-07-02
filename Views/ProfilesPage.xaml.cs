using Microsoft.Extensions.DependencyInjection;
using SoundMgr.ViewModels;
using System.Windows.Controls;

namespace SoundMgr.Views;

public partial class ProfilesPage : Page
{
    public ProfilesPage()
    {
        InitializeComponent();
        DataContext = App.Services.GetRequiredService<ProfilesPageViewModel>();
    }
}
