using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Threading;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace ThunderFlash.GUI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
		DataContext = new ThunderFlash.GUI.ViewModels.MainViewModel();
    }
	
	
	public void OnShowSettings(object? sender, RoutedEventArgs args)
	{
		var settingsWindow = new ThunderFlash.GUI.Views.SettingsWindow();
		settingsWindow.Show();
	}
	
	
	public void OnShowAboutProgram(object? sender, RoutedEventArgs args)
	{
		var dialog = new ThunderFlash.GUI.Views.AboutProgramDialog();
		dialog.Show();
	}
	
	
}