using Microsoft.Extensions.DependencyInjection;
using SoundMgr.ViewModels;
using System.Windows.Controls;

namespace SoundMgr.Views;

public partial class MixerPage : Page
{
    private readonly MixerPageViewModel _vm;

    public MixerPage()
    {
        InitializeComponent();
        _vm = App.Services.GetRequiredService<MixerPageViewModel>();
        DataContext = _vm;
        
        IsVisibleChanged += (_, e) => { if (e.NewValue is true) _vm.Refresh(); };
    }
}
