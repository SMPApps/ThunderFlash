using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.ComponentModel.DataAnnotations;

namespace ThunderFlash.Core;


[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class GuiOnlyAttribute : Attribute
{
}

public class Settings
{
	//GUI
	[GuiOnly]
	[Display(Name = "Dark mode", GroupName = "GUI Appearance")]
	public bool darkMode { get; set; } = true;
	
	
	//Flashing
	[Display(Name = "Verify flashed device after flashing", GroupName = "Flashing")]
	public bool verifyFlashedDevice { get; set; } = true;
	
	
	//DeviceImage from network
	[Display(Name = "Verify image from Web before flashing", GroupName = "Network")]
	public bool verifyWebImage { get; set; } = true;
	[Display(Name = "Ask user for checksum (some servers don't provides it)", GroupName = "Network")]
	public bool askForUserForCheckSum { get; set; } = false;
	
	
	public Settings Copy()
	{
		return (Settings)this.MemberwiseClone();
	}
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
	
	
	public void setSettings(Settings settings)
	{
		this.Settings = settings;
	}
	
}