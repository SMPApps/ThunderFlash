using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;
using System;
using System.Threading;

namespace ThunderFlash.GUI.Views;

public partial class FlashingDialog : Window
{
	public FlashingDialog()
    {
        InitializeComponent();
    }
	
    public FlashingDialog(ThunderFlash.GUI.ViewModels.MainViewModel BaseDataContext)
    {
        InitializeComponent();
		DataContext = BaseDataContext;
    }
	
	public void update(string status, int percent)
	{
		Dispatcher.UIThread.Post(() =>
		{
			ProgressBar.Value = percent;
			if (status != null)
			{
				StatusLabel.Text = status;
			}
		});
	}
	
	private void OnCancel(object sender, RoutedEventArgs args)
	{
		if (DataContext is ThunderFlash.GUI.ViewModels.MainViewModel vm)
		{
			vm.CancelFlashing();
		}
	}
	
	
}