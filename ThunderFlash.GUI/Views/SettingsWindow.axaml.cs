using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace ThunderFlash.GUI.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
		
		var vm = new ThunderFlash.GUI.ViewModels.SettingsViewModel();
        vm.CloseRequested += () => Close();
        DataContext = vm;
    }
	
	
}