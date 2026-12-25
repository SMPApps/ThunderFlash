using System;
using System.IO;
using System.Management;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using Tmds.DBus.Protocol;

namespace ThunderFlash.Core;


//Class for locking and unlocking device in Linux system
[SupportedOSPlatform("linux")]
public class LockLinuxDevice : ILockDevice
{
	
	//UDisks2 service
	private const string UDisks2Service = "org.freedesktop.UDisks2";
	private const int O_SYNC = 0x101000;
	
	private const int POSIX_FADV_DONTNEED = 4;
	[DllImport("libc", SetLastError = true)]
	private static extern int posix_fadvise(SafeFileHandle fd, long offset, long len, int advice);
	
	
	private string devicePath = "";
	
	private SafeFileHandle? devHandle;
	private FileStream deviceStream;
	private DBusConnection connection;
	
	
	public LockLinuxDevice(string devPath)
	{
		this.devicePath = devPath;
	}
	
	private async Task unmountDevice(string deviceName)
	{
		if (this.connection==null)
		{
			return;
		}
		string prefix = char.IsDigit(deviceName[^1]) ? $"{deviceName}p" : deviceName;
	
		//Unmount all partitions if exists (e.g. sdb1, sdb2, ... , sdb9)
        for (int i = 1; i <= 9; i++)
        {
            string partitionPath = $"/org/freedesktop/UDisks2/block_devices/{prefix}{i}";
            try
            {
                var writer = this.connection.GetMessageWriter();
                writer.WriteMethodCallHeader(
                    destination: UDisks2Service,
                    path: partitionPath,
                    @interface: "org.freedesktop.UDisks2.Filesystem",
                    signature: "a{sv}",
                    member: "Unmount");

                var dictStart = writer.WriteDictionaryStart();
                writer.WriteDictionaryEnd(dictStart);

               await this.connection.CallMethodAsync(writer.CreateMessage());
            }
            catch (Exception)
            {
                //Partition not exists
            }
        }
	}	
	
	
	private async Task<SafeFileHandle> getUDisksDevStream()
	{
		string deviceName = Path.GetFileName(devicePath);
		string uDisksDevPath = "/org/freedesktop/UDisks2/block_devices/"+deviceName;
		
		this.connection = new DBusConnection(DBusAddress.System!);
        await this.connection.ConnectAsync();
		
		await unmountDevice(deviceName);
		
		var writer = connection.GetMessageWriter();
        writer.WriteMethodCallHeader(
            destination: UDisks2Service,
            path: uDisksDevPath,
            @interface: "org.freedesktop.UDisks2.Block",
            signature: "sa{sv}",
            member: "OpenDevice");
			
		
		writer.WriteString("rw");

        var dictStart = writer.WriteDictionaryStart();
        writer.WriteDictionaryEnd(dictStart);

        var message = writer.CreateMessage();

        SafeFileHandle devHandle = await this.connection.CallMethodAsync(message, (Message response, object? state) =>
        {
            var reader = response.GetBodyReader();
            return reader.ReadHandle<SafeFileHandle>()!;
        });

        return devHandle;
		
		
	}
	

	public FileStream getLockedDeviceStream()
	{
		this.devHandle = Task.Run(() => getUDisksDevStream()).GetAwaiter().GetResult();
		
		this.deviceStream = new FileStream(devHandle, FileAccess.ReadWrite, bufferSize: 1024 * 1024, isAsync: false);
		return this.deviceStream;
	}
	
	
	public FileStream prepareDeviceForVerify()
	{
		
		this.deviceStream.Flush(flushToDisk: true);
		posix_fadvise(this.devHandle!, 0, 0, POSIX_FADV_DONTNEED);
		this.deviceStream.Position = 0;
		return this.deviceStream;
	}

	public void unlockDevice()
	{
		if (this.devHandle!= null)
		{
			this.devHandle.Dispose();
		}
		if (this.deviceStream != null)
		{
			this.deviceStream.Dispose();
		}
		if (this.connection!=null)
		{
			this.connection.Dispose();
		}
	}
	
}