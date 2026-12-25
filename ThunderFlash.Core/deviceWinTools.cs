using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Versioning;

namespace ThunderFlash.Core;

//Tools for physical devices in Windows system
[SupportedOSPlatform("windows")]
public class DeviceWinTools : IDeviceTools
{

	private IEnumerable<ManagementBaseObject> queryDevices(string? devicePath = null)
	{

		string query = "SELECT * FROM Win32_DiskDrive";
		if (devicePath != null)
		{
			//WMI requires path with double slashes (e.g. \\\\.\\PHYSICAlDRIVE1)
			query += " WHERE DeviceID='"+devicePath.Replace("\\", "\\\\")+"'";
		}
			
		using var searcher = new ManagementObjectSearcher(query);
		using var devices = searcher.Get();

		if (devices == null)
		{
			yield return null;
		}
			
		foreach (ManagementBaseObject device in devices)
		{
			yield return device;
		}
		
	}
	
	public List<Device> listDevices(bool onlyRemovable=true)
	{
		List<Device> listDevices = new List<Device> {};
		try
		{
			foreach (var device in queryDevices())
			{
				if  (onlyRemovable==true)
				{
					string mediaType = device["MediaType"]?.ToString() ?? "";
					bool removable = mediaType.ToLower().Contains("removable");
					if (onlyRemovable==false | removable)
					{
						listDevices.Add(new Device(device["DeviceID"].ToString()));
					}
				}
				else
				{
					listDevices.Add(new Device(device["DeviceID"].ToString()));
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
		try
		{
			foreach (var device in queryDevices(devicePath))
			{
				string mediaType = device["MediaType"]?.ToString() ?? "";
				bool removable = mediaType.ToLower().Contains("removable");
				return removable;
			}
		}
		catch
		{
			return false;
		}
		return false;
	}
	
	public string getPrettyName(string devicePath)
	{
		try
		{
			foreach (var device in queryDevices(devicePath))
			{
				return device["Model"].ToString();
			}
		}
		catch
		{
			return "";
		}
		return "";
	}
	
	
	public long getSize(string devicePath)
	{
		try
		{
			string driveNumber = new string(devicePath.Where(char.IsDigit).ToArray());
			
			var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
			var query = new ObjectQuery($"SELECT Size FROM MSFT_Disk WHERE Number = {driveNumber}");

			using var searcher = new ManagementObjectSearcher(scope, query);
			using var disks = searcher.Get();
			
			foreach (ManagementBaseObject disk in disks)
			{
				if (disk["Size"] != null)
				{
					
					return long.Parse(disk["Size"].ToString());
				}
			}
		}
		catch
		{
			return 0;
		}
		return 0;
	}
	
	public List<string> getMountPoints(string devicePath)
	{
		//In Windows letters are mount points
		var driveLetters = new List<string>();
        
		try
		{
			
			foreach (ManagementBaseObject baseDevice in queryDevices(devicePath))
			{
				if (baseDevice is not ManagementObject device) continue;
				
				foreach (ManagementObject partition in device.GetRelated("Win32_DiskPartition"))
				{
					using (partition)
					{
						foreach (ManagementObject logical in partition.GetRelated("Win32_LogicalDisk"))
						{
							using (logical)
							{
								string letter = logical["DeviceID"]?.ToString();
								if (!string.IsNullOrEmpty(letter))
								{
									driveLetters.Add(letter);
								}
							}
						}
					}
				}
			}
			
		}
		catch (Exception err)
		{
			Console.WriteLine(err.Message);
		}

        return driveLetters;
	}
	
}
