using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;

namespace ThunderFlash.Core;

//Base interface for LockDevice
public interface ILockDevice
{
    FileStream getLockedDeviceStream();
	FileStream prepareDeviceForVerify();
    void unlockDevice();
}

//Base interface for DeviceTools
public interface IDeviceTools
{
	List<Device> listDevices(bool onlyRemovable=true);
	bool isRemovable(string devicePath);
	string getPrettyName(string devicePath);
	long getSize(string devicePath);
	List<string> getMountPoints(string devicePath);
}


//For listDevices
public static class DeviceTools
{
	public static List<Device> listDevices(bool onlyRemovable=true)
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return new DeviceWinTools().listDevices(onlyRemovable);
		}
		else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			return new DeviceLinuxTools().listDevices(onlyRemovable);
		} 
		return new List<Device> {};
	}
}



//Class that represents physical device
public class Device
{
	//Properties
	public string Path = "";
	public string? PrettyName;
	public bool Removable = false;
	public long Size = 0;
	public int GBSize = 0;
	public List<string> MountPoints = new List<string>();
	
	
	private ILockDevice? lockDevice;
	private IDeviceTools? deviceTools;
	
	
	public Device(string? path = null)
	{
		this.Path = path;
		createDeviceInterfaces();
		updateProperties();
	}
	
	
	
	public override string ToString()
	{
		string n="";
		if (this.PrettyName != null && this.PrettyName.Length>0)
		{
			n = this.PrettyName;
		}
		else
		{
			n = this.Path;
		}
		n += " "+(this.GBSize.ToString() ?? string.Empty)+" GB ";
		
		foreach (string mountPoint in this.MountPoints)
		{
			n += mountPoint+" ";
		}
		return n;
	}
	
	
	//Compare only by device path (other properties can be unknown or invalid)
	public bool Equals(Device? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;

        return Path == other.Path;
    }
	
	public override bool Equals(object? obj) => Equals(obj as Device);
	
	public override int GetHashCode() => HashCode.Combine(Path);
	
	public static bool operator ==(Device? left, Device? right) => Equals(left,right);
	public static bool operator !=(Device? left, Device? right) => !Equals(left,right);
	
	
	
	
	private void createDeviceInterfaces()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			this.lockDevice = new LockWinDevice(Path);
			this.deviceTools = new DeviceWinTools();
		}
		else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			this.lockDevice = new LockLinuxDevice(Path);
			this.deviceTools = new DeviceLinuxTools();
		}
	}		
	
	
	//(Un)Locking
	public FileStream? getLockedDeviceStream()
	{
		if (this.lockDevice == null)
		{
			return null;
		}
		
		return this.lockDevice.getLockedDeviceStream();
	}
	
	public FileStream prepareDeviceForVerify()
	{
		return this.lockDevice.prepareDeviceForVerify();
	}
	
	public void unlockDevice()
	{
		if (this.lockDevice == null)
		{
			return;
		}
		this.lockDevice.unlockDevice();
	}
	
	
	//Properties
	public void updateRemovable()
	{
		this.Removable = this.deviceTools.isRemovable(this.Path);
	}
	
	public void updatePrettyName()
	{
		this.PrettyName = this.deviceTools.getPrettyName(this.Path);
	}
	
	public void updateSize()
	{
		this.Size = this.deviceTools.getSize(this.Path);
		this.GBSize = (int)Math.Round((double)this.Size/1024/1024/1024);
	}
	
	public void updateMountPoints()
	{
		this.MountPoints = this.deviceTools.getMountPoints(this.Path);
	}
	
	public void updateProperties()
	{
		updateRemovable();
		updatePrettyName();
		updateSize();
		updateMountPoints();
	}
	
}

