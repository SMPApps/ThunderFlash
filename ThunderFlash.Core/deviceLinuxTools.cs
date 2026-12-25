using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.Versioning;

namespace ThunderFlash.Core;

//Tools for physical devices in Linux system
[SupportedOSPlatform("linux")]
public class DeviceLinuxTools : IDeviceTools
{
	
	public List<Device> listDevices(bool onlyRemovable=true)
	{
		List<Device> listDevices = new List<Device> {};
		try
		{
			foreach (var device in Directory.GetDirectories("/sys/block"))
			{
				if (onlyRemovable==true)
				{
					string removable;
					try
					{
						removable = File.ReadAllText(Path.Combine("/sys/block", device, "removable")).Trim();
					}
					catch
					{
						continue;
					}
					
					if (onlyRemovable==false | removable == "1")
					{
						listDevices.Add(new Device("/dev/"+Path.GetFileName(device)));
					}
				}
				else
				{
					listDevices.Add(new Device("/dev/"+Path.GetFileName(device)));
				}
			}
		}
		catch
		{
		}
		return listDevices;		
	}
	
	public bool isRemovable(string devicePath)
	{
		string? removable;
		try
		{
			removable = File.ReadAllText(Path.Combine("/sys/block", Path.GetFileName(devicePath), "removable")).Trim();
		}
		catch
		{
			return false;
		}
		return (removable == "1");
	}
	
	public string getPrettyName(string devicePath)
	{
		string? name=null;
		try
		{
			name = File.ReadAllText(Path.Combine("/sys/block", Path.GetFileName(devicePath), "device", "vendor")).Trim()+" "+File.ReadAllText(Path.Combine("/sys/block", Path.GetFileName(devicePath), "device", "model")).Trim();
		}
		catch
		{
			return "";
		}
		return name;
	}
	
	public long getSize(string devicePath)
	{
		try
		{
			return 512*long.Parse(File.ReadAllText(Path.Combine("/sys/block", Path.GetFileName(devicePath), "size")).Trim());
		}
		catch
		{
			return 0;
		}
	}
	
	public List<string> getMountPoints(string devicePath)
	{
		List<string> mountPoints = new List<string>();
		if (string.IsNullOrWhiteSpace(devicePath) || !File.Exists("/proc/mounts"))
			return mountPoints;

		try
		{
			foreach (string line in File.ReadLines("/proc/mounts"))
			{
				string[] parts = line.Split(' ');
				if (parts.Length < 2) continue;

				string dev = parts[0];
				string mount = parts[1];

				if (dev.Equals(devicePath, StringComparison.Ordinal) ||
					(dev.StartsWith(devicePath, StringComparison.Ordinal) && 
					 dev.Length > devicePath.Length && 
					 (char.IsDigit(dev[devicePath.Length]) || dev[devicePath.Length] == 'p')))
				{
					string cleanMount = mount.Replace(@"\040", " ");
					mountPoints.Add(cleanMount);
				}
			}
		}
		catch
		{
		}

		return mountPoints;
		
	}
	
}