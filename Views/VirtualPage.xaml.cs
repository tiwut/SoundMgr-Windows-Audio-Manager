using Microsoft.Extensions.DependencyInjection;
using SoundMgr.ViewModels;
using System.Windows.Controls;

namespace SoundMgr.Views;

public partial class VirtualPage : Page
{
    private readonly VirtualPageViewModel _vm;

    public VirtualPage()
    {
        InitializeComponent();
        _vm = App.Services.GetRequiredService<VirtualPageViewModel>();
        DataContext = _vm;
        IsVisibleChanged += (_, e) => { if (e.NewValue is true) _vm.Refresh(); };
    }
}
