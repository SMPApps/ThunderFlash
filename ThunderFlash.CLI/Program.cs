using System;
using System.IO;
using System.Linq;
using CommandLine;

namespace ThunderFlash.Cli;

[Verb("list-devices", HelpText="List removable devices (that can be flashed)")]
class ListDevicesOptions
{
	[Option('a', "all", Required = false, HelpText="List all devices (on your own risk)")]
	public bool all { get; set; }
}

[Verb("flash", HelpText="Flash device image to physical device")]
public class FlashOptions
{
	[Option('i', "imagePath", Required = true, HelpText="Device Image path")]
	public string imagePath { get; set; }
	
	[Option('o', "devicePath", Required = true, HelpText="Device path")]
	public string devicePath { get; set; }
	
	[Option('w', "no-warning", Required = false, HelpText="Disable warning (on your own risk)")]
	public bool no_warning { get; set; }
	
}

[Verb("info", HelpText="About Program")]
public class InfoOptions
{
}

class Program
{
	
	static void Main(string [] args)
	{
		AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
		{
			File.WriteAllText("crash_cli.txt", args.ExceptionObject.ToString());
		};
		
		bool fromGUI = false;
		string? pipeName = null;
		
		//from-gui arg means that process is background worker for GUI
		if (args.Length > 1 && args[0] == "from-gui")
		{
			pipeName = args[1];
			fromGUI = true;
			args = args.Skip(2).ToArray();
		}
		
		Parser.Default.ParseArguments<ListDevicesOptions, FlashOptions, InfoOptions>(args)
		.WithParsed<ListDevicesOptions>(options => listDevices(options))
		.WithParsed<FlashOptions>(options => Flash.flashImageToDevice(options, fromGUI, pipeName))
		.WithParsed<InfoOptions>(options => showAboutProgram(options));
	}
	
	static void listDevices(ListDevicesOptions options)
	{
		foreach (var devicePath in ThunderFlash.Core.DeviceTools.listDevices(!options.all))
		{
			Console.WriteLine(devicePath.Path+" "+devicePath.ToString());
		}
	}
	
	static void showAboutProgram(InfoOptions options)
	{
		Console.WriteLine("ThunderFlash "+ThunderFlash.Core.AboutProgram.AppVersion.ToString());
		Console.WriteLine(ThunderFlash.Core.AboutProgram.AppAuthor+" "+ThunderFlash.Core.AboutProgram.AppCopyright);
		Console.WriteLine("GitHub repository: "+ThunderFlash.Core.AboutProgram.RepoUrl);
		Console.WriteLine(ThunderFlash.Core.AboutProgram.AppDescription);
		Console.WriteLine(ThunderFlash.Core.AboutProgram.AppLibs);
	}
	
}
