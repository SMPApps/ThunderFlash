using Avalonia.Controls;

namespace ThunderFlash.GUI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
		DataContext = new ThunderFlash.GUI.ViewModels.MainViewModel();
    }
	
}