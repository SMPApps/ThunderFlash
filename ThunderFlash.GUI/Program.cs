using Avalonia;
using Avalonia.Threading;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Linq;
using System.Threading;
using System.Collections.Generic;

namespace ThunderFlash.GUI;

sealed class Program
{
	
	
    // Initialization code
    [STAThread]
    public static void Main(string[] args) {
		
		AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
		{
			File.WriteAllText("crash.txt", args.ExceptionObject.ToString());
		};
		
		BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
	}	
	
	
	public static void ShowStartupError(string errMsg)
	{
		BuildAvaloniaApp().SetupWithoutStarting();
		
		var cancelToken = new CancellationTokenSource();
		
		var errWindow = new ThunderFlash.GUI.Views.InfoWarnErrDialog(Views.DialogType.Error, errMsg);
		errWindow.Closed += (_, _) => cancelToken.Cancel();
		errWindow.Show();
		
		Dispatcher.UIThread.MainLoop(cancelToken.Token);
		
	}
    

    // Avalonia configuration
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
