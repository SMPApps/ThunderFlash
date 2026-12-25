using System;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace ThunderFlash.GUI.Views;

public enum DialogType
{
	Info,
	Warning,
	Error,
	Success
}

public enum DialogButtonResult
{
	OK,
	Cancel
}

public partial class InfoWarnErrDialog : Window
{
	
	public InfoWarnErrDialog()
    {
        InitializeComponent();
    }
	
    public InfoWarnErrDialog(DialogType type, string text="")
    {
        InitializeComponent();
		
		string iconName = "ThunderFlash";
		switch (type)
		{
			case DialogType.Info:
				iconName = "info";
				break;
				
			case DialogType.Warning:
				iconName  = "warning";
				break;
				
			case DialogType.Error:
				iconName = "error";
				break;
				
			case DialogType.Success:
				iconName = "success";
				break;
		}	
		
		var iconUri = new Uri($"avares://ThunderFlash/Assets/{iconName}.png");
		if (AssetLoader.Exists(iconUri))
		{
			using var iconStream = AssetLoader.Open(iconUri);
			Icon.Source = new Bitmap(iconStream);
		}
		

		if (text!=null) 
		{
			Text.Text = text;
		}
		
		if (type==DialogType.Warning)
		{
			CancelButton.IsVisible = true;
		}
		else
		{
			CancelButton.IsVisible = false;
		}
    }
	
	
	public void OnOK(object sender, RoutedEventArgs args)
	{
		Close(DialogButtonResult.OK);
	}
	
	public void OnCancel(object sender, RoutedEventArgs args)
	{
		Close(DialogButtonResult.Cancel);
	}
	
		
}