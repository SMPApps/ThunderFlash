using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;
using System;
using System.Threading;
using System.Reflection;
using System.Linq;


namespace ThunderFlash.GUI.Views;

public partial class AboutProgramDialog : Window
{
	
	public AboutProgramDialog()
    {
        InitializeComponent();
		
		var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
   
		string _projVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
		string AppVersion = _projVersion?.Split('+')[0] ?? assembly.GetName().Version?.ToString(3) ?? "1.0.0";
		
		string AppAuthor = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "";
		
		string AppCopyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "© 2026";
		
		string AppDescription = "ThunderFlash is simple multi-platform app that flashes raw disks images into physical devices.";
		
		string AppLibs = "Used technologies and libraries:\n - C# and .NET\n - Avalonia UI\n - CommunityToolkit.MVVM\n - SharpCompress\n - CommandLineParser";
		
		Version.Text = AppVersion;
		Author.Text = AppAuthor;
		Copyright.Text = AppCopyright;
		Description.Text = AppDescription;
		Libs.Text = AppLibs;
		
		
		
		
	
	}
		
	public async void OnOpenRepoURL(object sender, RoutedEventArgs args)
	{
		var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
		
		string RepoUrl = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                              .FirstOrDefault(m => m.Key == "RepositoryUrl")?.Value 
                      ?? "https://github.com/SMPApps/ThunderFlash";
		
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