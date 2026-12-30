using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace ThunderFlash.Core;


[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class GuiOnlyAttribute : Attribute
{
}

public class Settings
{
	[GuiOnly]
	public bool darkMode { get; set; } = true;
	
	//Flashing
	public bool verifyFlashedDevice { get; set; } = true;
	
	//DeviceImage from network
	public bool verifyWebImage { get; set; } = true;
	public bool askForUserForSUM { get; set; } = false;
}


public class SettingsManager
{
	
	string SettingsPath = "";
	string SettingsDir = "";
	public Settings Settings = new Settings();
	
	
	private static readonly Lazy<SettingsManager> _instance = 
        new Lazy<SettingsManager>(() => new SettingsManager());

    public static SettingsManager Instance => _instance.Value;
	
	
	
	public SettingsManager()
	{
		
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			this.SettingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData\\Roaming\\ThunderFlash");
		}
		else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			this.SettingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config/ThunderFlash");
		}
		
		this.SettingsPath = Path.Combine(SettingsDir, "settings.json");
		
		try
		{
			Directory.CreateDirectory(SettingsDir);
		}
		catch
		{
		}
			
		loadSettings();
	}
	
	public void loadSettings()
	{
		string jsonString = "";
		try
		{
			jsonString = File.ReadAllText(SettingsPath);
			this.Settings = JsonSerializer.Deserialize<Settings>(jsonString);
		}
		catch
		{
		}
		
		
		
	}
	
	public void saveSettings()
	{
		var options = new JsonSerializerOptions 
		{ 
			WriteIndented = true 
		};
		
		try
		{
			string jsonString = JsonSerializer.Serialize(this.Settings, options);
			File.WriteAllText(SettingsPath, jsonString);
		}
		catch
		{
		}
		
	}
	
}