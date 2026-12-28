using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;
using System;
using System.Threading;
using System.Linq;

namespace ThunderFlash.GUI.Views;

public partial class AboutProgramDialog : Window
{
	
	public AboutProgramDialog()
    {
        InitializeComponent();
		
		Version.Text = ThunderFlash.Core.AboutProgram.AppVersion;
		Author.Text = ThunderFlash.Core.AboutProgram.AppAuthor;
		Copyright.Text = ThunderFlash.Core.AboutProgram.AppCopyright;
		Description.Text = ThunderFlash.Core.AboutProgram.AppDescription;
		Libs.Text = ThunderFlash.Core.AboutProgram.AppLibs;
	
	}
		
	public async void OnOpenRepoURL(object sender, RoutedEventArgs args)
	{
		string RepoUrl = ThunderFlash.Core.AboutProgram.RepoUrl;
		
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow is { } mainWindow)
		{
			var topLevel = TopLevel.GetTopLevel(mainWindow);
			if (topLevel?.Launcher is { } launcher)
			{
				await launcher.LaunchUriAsync(new Uri(RepoUrl));
			}
		}
		
    }
	
}