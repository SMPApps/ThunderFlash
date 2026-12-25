using System;
using System.IO;
using System.Management;
using System.Diagnostics;
using System.Threading;
using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Collections.Generic;
using System.Runtime.Versioning;
using System.Management;

namespace ThunderFlash.Core;

//Class for locking and unlocking device in Windows system

[SupportedOSPlatform("windows")]
public class LockWinDevice : ILockDevice
{
	
	//Windows API constants
	private const uint GENERIC_READ = 0x80000000;
    private const uint GENERIC_WRITE = 0x40000000;
    private const uint FILE_SHARE_READ = 0x00000001;
    private const uint FILE_SHARE_WRITE = 0x00000002;
	private const uint FILE_SHARE_DELETE = 0x00000004;
	private const uint FILE_FLAG_NO_BUFFERING = 0x20000000;
	private const uint FILE_FLAG_WRITE_THROUGH = 0x80000000;
    private const uint OPEN_EXISTING = 3;
    
    private const uint FSCTL_LOCK_VOLUME = 0x00090018;
    private const uint FSCTL_DISMOUNT_VOLUME = 0x00090020;
	private const uint FSCTL_ALLOW_EXTENDED_DASD_IO = 0x00090083;
	
	private const uint IOCTL_DISK_SET_DRIVE_LAYOUT_EX = 0x0007c014;
	private const uint IOCTL_DISK_UPDATE_PROPERTIES = 0x0007c1a0;
    private const uint IOCTL_DISK_DELETE_DRIVE_LAYOUT = 0x0007c100; 
	private const uint IOCTL_DISK_CREATE_DISK = 0x0007c05c;
	private const uint IOCTL_STORAGE_GET_DEVICE_NUMBER = 0x002D1080;
	
	//Windows API structures
	[StructLayout(LayoutKind.Sequential)]
    private struct STORAGE_DEVICE_NUMBER
    {
        public int DeviceType;
        public int DeviceNumber;
        public int PartitionNumber;
    }
	
	//DLL imports
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName, uint dwDesiredAccess, uint dwShareMode,
        IntPtr lpSecurityAttributes, uint dwCreationDisposition,
        uint dwFlagsAndAttributes, IntPtr hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        SafeFileHandle hDevice, uint dwIoControlCode,
        IntPtr lpInBuffer, uint nInBufferSize,
        IntPtr lpOutBuffer, uint nOutBufferSize,
        ref uint lpBytesReturned, IntPtr lpOverlapped);
	
	
	[DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(
        SafeFileHandle hFile, byte[] lpBuffer, uint nNumberOfBytesToWrite,
        out uint lpNumberOfBytesWritten, IntPtr lpOverlapped);
	
	[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr FindFirstVolume([Out] StringBuilder lpszVolumeName, uint cchBufferLength);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool FindNextVolume(IntPtr hFindVolume, [Out] StringBuilder lpszVolumeName, uint cchBufferLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FindVolumeClose(IntPtr hFindVolume);
	
	[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool DeleteVolumeMountPoint(string lpszVolumeMountPoint);
	
	[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool GetVolumePathNamesForVolumeNameW(
        string lpszVolumeName,
        [Out] char[] lpszVolumePathNames,
        uint cchBufferLength,
        out uint lpcchReturnLength);
		
		
	
	private SafeFileHandle? hDevice;
	private List<SafeFileHandle> hVolumes = new List<SafeFileHandle> {};
	private string devicePath = "";
	private FileStream deviceStream;
	
	
	public LockWinDevice(string devPath)
	{
		this.devicePath = devPath;
	}
		
	
	//Device
	
	private SafeFileHandle lockWinDevice(bool aggressiveMode=false)
	{
		
		SafeFileHandle hDevice = CreateFile(
            devicePath,
            GENERIC_READ | GENERIC_WRITE,
            FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero,
            OPEN_EXISTING,
            FILE_FLAG_WRITE_THROUGH | FILE_FLAG_NO_BUFFERING,
            IntPtr.Zero);
		
		
		uint bytesReturned = 0;
		
		DeviceIoControl(hDevice, FSCTL_ALLOW_EXTENDED_DASD_IO, IntPtr.Zero, 0, IntPtr.Zero, 0, ref bytesReturned, IntPtr.Zero);
		
		if (aggressiveMode)
		{
			clearDeviceByWMI();
		}
		
		//Important: flash boot sector with zeros at first. Windows will detect device as broken that allows app to flash it without any permissions issues
		byte[] zeroSector = new byte[512]; 
		
		bool writeSuccess = WriteFile(hDevice, zeroSector, (uint)zeroSector.Length, out uint bytesWritten, IntPtr.Zero);
		
		if (!writeSuccess)
        {
            throw new System.ComponentModel.Win32Exception("Flashing error:\n"+Marshal.GetLastWin32Error());
        }
		
		Thread.Sleep(100);
        
        DeviceIoControl(hDevice, IOCTL_DISK_UPDATE_PROPERTIES, IntPtr.Zero, 0, IntPtr.Zero, 0, ref bytesReturned, IntPtr.Zero);
		
		Thread.Sleep(100);
		
		return hDevice;
	}
	
	private void clearDeviceByWMI()
	{
		string deviceNumber = new string(devicePath.Where(char.IsDigit).ToArray());

		var scope = new ManagementScope(@"\\.\root\Microsoft\Windows\Storage");
		scope.Connect();

		var query = new ObjectQuery($"SELECT * FROM MSFT_Disk WHERE Number = {deviceNumber}");
		using var searcher = new ManagementObjectSearcher(scope, query);

		foreach (ManagementObject disk in searcher.Get())
		{
			if ((bool)disk["IsReadOnly"])
			{
				var readOnlyParams = disk.GetMethodParameters("SetAttributes");
				readOnlyParams["IsReadOnly"] = false;
				disk.InvokeMethod("SetAttributes", readOnlyParams, null);
			}

			var clearParams = disk.GetMethodParameters("Clear");
			clearParams["RemoveData"] = true;
			clearParams["RemoveOEM"] = true;

			disk.InvokeMethod("Clear", clearParams, null);
		}
	}
	
	private void clearDeviceByDiskPart()
	{
		int deviceNumber = int.Parse(new string(devicePath.Where(char.IsDigit).ToArray()));
		
		string script = Path.GetTempFileName();
		File.WriteAllLines(script, new[]
		{
			$"select disk {deviceNumber}",
			"attributes disk clear readonly", 
			"clean",                          
			"rescan"                          
		});

		try
		{
			var psi = new ProcessStartInfo
			{
				FileName = "diskpart.exe",
				Arguments = $"/s \"{script}\"",
				UseShellExecute = false,
				CreateNoWindow = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true
			};

			using var process = Process.Start(psi) 
				?? throw new Exception("Diskpart error.");

			string output = process.StandardOutput.ReadToEnd();
			process.WaitForExit();

			if (process.ExitCode != 0)
			{
				throw new Exception($"Diskpart error ({process.ExitCode}): {output}");
			}
		}
		finally
		{
			if (File.Exists(script))
			{
				File.Delete(script);
			}
		}
	}
	
	private void resetDevice()
	{
		string? pnpDeviceId = null;

		using (var searcher = new ManagementObjectSearcher("SELECT DeviceID, PNPDeviceID FROM Win32_DiskDrive"))
		{
			foreach (ManagementObject disk in searcher.Get())
			{
				if (string.Equals(disk["DeviceID"]?.ToString(), devicePath, StringComparison.OrdinalIgnoreCase))
				{
					pnpDeviceId = disk["PNPDeviceID"]?.ToString();
					break;
				}
			}
		}

		if (string.IsNullOrEmpty(pnpDeviceId))
			throw new Exception($"No PNPDeviceID found for {devicePath}");

		var psi = new ProcessStartInfo
		{
			FileName = "pnputil.exe",
			Arguments = $"/restart-device \"{pnpDeviceId}\"",
			UseShellExecute = false,
			CreateNoWindow = true,
			RedirectStandardOutput = true
		};

		using var process = Process.Start(psi);
		process?.WaitForExit();
	}
	
	
	
	
	//Volumes
	
	private SafeFileHandle lockWinVolume(string volumePath, bool aggressiveMode=false)
    {
        SafeFileHandle hVolume = CreateFile(
            volumePath,
            GENERIC_READ | GENERIC_WRITE,
            FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero,
            OPEN_EXISTING,
            FILE_FLAG_WRITE_THROUGH,
            IntPtr.Zero);


		uint bytesReturned = 0;
		
		if (!DeviceIoControl(hVolume, FSCTL_LOCK_VOLUME, IntPtr.Zero, 0, IntPtr.Zero, 0, ref bytesReturned, IntPtr.Zero))
		{
			hVolume.Close();
			throw new System.ComponentModel.Win32Exception("Locking volume error:\n"+Marshal.GetLastWin32Error());
		}
		
		if (!DeviceIoControl(hDevice, FSCTL_DISMOUNT_VOLUME, IntPtr.Zero, 0, IntPtr.Zero, 0, ref bytesReturned, IntPtr.Zero))
		{
			hVolume.Close();
			throw new System.ComponentModel.Win32Exception("Cannot unmount device:\n"+Marshal.GetLastWin32Error());
		}
		
		if (aggressiveMode)
		{
			foreach (string mountPoint in getLettersFromVolume(volumePath))
			{
				DeleteVolumeMountPoint(mountPoint);
			}
		}
            
		this.hVolumes.Add(hVolume);
		return hVolume;
    }
	
	
	private List<string> winDeviceVolumes()
    {
		int deviceNumber = int.Parse(new string(devicePath.Where(char.IsDigit).ToArray()));
		
        var volumes = new List<string>();
        var volumeName = new StringBuilder(1024);

        IntPtr findHandle = FindFirstVolume(volumeName, (uint)volumeName.Capacity);
        if (findHandle == new IntPtr(-1))
		{
			return volumes;
		}

        try
        {
            do
            {
                string volumePath = volumeName.ToString().TrimEnd('\\');

                using SafeFileHandle volHandle = CreateFile(
                    volumePath,
                    GENERIC_READ,
                    FILE_SHARE_READ | FILE_SHARE_WRITE,
                    IntPtr.Zero, OPEN_EXISTING, 0, IntPtr.Zero);

                if (deviceNumber == getDeviceNumberFromVolume(volHandle))
                {
                    volumes.Add(volumePath);
                }
            }
            while (FindNextVolume(findHandle, volumeName, (uint)volumeName.Capacity));
        }
        finally
        {
            FindVolumeClose(findHandle);
        }
		
        return volumes;
		
    }
	
	private int getDeviceNumberFromVolume(SafeFileHandle volHandle)
    {
        int size = Marshal.SizeOf<STORAGE_DEVICE_NUMBER>();
        IntPtr buffer = Marshal.AllocHGlobal(size);
        try
        {
			uint bytesReturned = 0;
            if (DeviceIoControl(volHandle, IOCTL_STORAGE_GET_DEVICE_NUMBER, IntPtr.Zero, 0, buffer, (uint)size, ref bytesReturned, IntPtr.Zero))
            {
                var sdn = Marshal.PtrToStructure<STORAGE_DEVICE_NUMBER>(buffer);
                return sdn.DeviceNumber;
            }
            return -1;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
	
	private List<string> getLettersFromVolume(string volumePath)
    {
		List<string> letters = new List<string>();
		
        if (!volumePath.EndsWith("\\"))
        {
            volumePath += "\\";
        }

        uint length = 0;
        GetVolumePathNamesForVolumeNameW(volumePath, null, 0, out length);

        if (length == 0)
        {
            return letters;
        }

        char[] buffer = new char[length];
        if (!GetVolumePathNamesForVolumeNameW(volumePath, buffer, length, out length))
        {
            throw new System.ComponentModel.Win32Exception("Cannot unmount volume:\n"+Marshal.GetLastWin32Error());
        }

        string rawPaths = new string(buffer);
        foreach (string letter in rawPaths.Split(new[] { '\0' }, StringSplitOptions.RemoveEmptyEntries))
		{
			letters.Add(letter);
		}
		return letters;
    }
	
	
	private FileStream _getLockedDeviceStream(bool aggressiveMode=false)
	{
		foreach (var letter in winDeviceVolumes())
        {
            lockWinVolume(letter, aggressiveMode);
        }
		
		this.hDevice = lockWinDevice(aggressiveMode);
		
		//Pause for system to detect device as broken (flashing first sector with zeros) - it disables Windows Security for this disc
		Thread.Sleep(1500);
		
		this.deviceStream = new FileStream(this.hDevice, FileAccess.ReadWrite, bufferSize: 1024 * 1024, isAsync: false);
		return this.deviceStream;
	}
	

	public FileStream getLockedDeviceStream()
	{
		try
		{
			return _getLockedDeviceStream();
		}
		catch
		{
			//Try more aggressive
			return _getLockedDeviceStream(true);
		}
	}
	
	public FileStream prepareDeviceForVerify()
	{
		
		this.deviceStream.Position = 0;
		return this.deviceStream;
	}
	
	
	public void unlockDevice()
	{
		foreach (var hVolume in hVolumes)
        {
			if (hVolume != null && !hVolume.IsClosed )
			{
				hVolume.Close();
			}
        }
        hVolumes.Clear();
		
		try
		{
			this.deviceStream.Flush();
		}
		catch
		{
		}
		
		
		if (this.hDevice != null)
		{
			uint bytesReturned = 0;
			DeviceIoControl(this.hDevice, IOCTL_DISK_UPDATE_PROPERTIES, IntPtr.Zero, 0, IntPtr.Zero, 0, ref bytesReturned, IntPtr.Zero);
			this.hDevice.Close();
			this.hDevice = null;
		}
		
		if (this.deviceStream != null)
		{
			this.deviceStream.Dispose();
			this.deviceStream = null;
		}
	
		
	}
	
}