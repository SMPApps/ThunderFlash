using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace ThunderFlash.GUI.Models;

public class Settings
{
	public bool darkMode { get; set; } = false;
}

public class SettingsManager
{
	
	string SettingsPath = "";
	string SettingsDir = "";
	public Settings Settings = new Settings();
	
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