using System;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;


namespace ThunderFlash.Core;


public class CancelException : Exception
{
	public CancelException()
	{
	}
	
	public CancelException(string msg)
		: base(msg)
	{
	}
	
	public CancelException(string msg, Exception innerException)
		: base(msg, innerException)
	{
	}
}


public class FlashImage
{
	
	public static void flashImageToDevice(string imagePath, Device device, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken, string? imagePassword=null)
	{
		if (!File.Exists(imagePath) && !WebImage.IsUrlValid(imagePath))
		{
			throw new Exception("Device image not exist!");
		}
		
		List<Device> avaibleDevices = DeviceTools.listDevices();
		if (!avaibleDevices.Contains(device))
		{
			throw new Exception("Device not exist! Check avaible devices by command thunderflash list-devices");
			
		}


		long bufferSize = 4*1024*1024;
		byte[] buffer = new byte[bufferSize];
		
		
		ImageStream imageStream = new ImageStream(imagePath, progress, cancelToken, imagePassword);
		
		if (device.Size < imageStream.TotalBytes)
		{
			throw new Exception("Device image is bigger that physical device!");
		}
		

		long totalBytes = imageStream.TotalBytes;
		long bytesWritten = 512;
		
		FileStream? devStream = null;
		
		string? errMsg = null;
		
		//3 tries due to Windows Security
		for (int i=0;i<3;i++)
		{
			errMsg = null;
			if (cancelToken.IsCancellationRequested)
			{
				throw new CancelException("Operation canceled by user");
			}
			try
			{
				devStream = device.getLockedDeviceStream();
				
				//Read and save boot sector from image (it will be flashed at the end)
				byte[] firstBuffer = new byte[512]; 
				int bootSectorBytesRead = imageStream.safeRead(firstBuffer);
			
				//Start position is 512 (boot sector of device flashed with zeros)
				devStream.Position = 512;
				
				
				int bytesRead=0;
				
				//Flash!
				int lastProc = -1;
				int proc=0;
				int numFlush = 1;
				while ((bytesRead = imageStream.safeRead(buffer))>0)
				{
					if (cancelToken.IsCancellationRequested)
					{
						throw new CancelException("Operation canceled by user");
					}
					devStream.Write(buffer, 0, bytesRead);
					bytesWritten += bytesRead;
					
					proc = (int)((double)(imageStream.Position) / totalBytes * 100.0);

					if (proc!=lastProc) {
						progress.Report((proc, "Flashing..."));
						lastProc = proc;
					}
					
					if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
					{
						if (bytesWritten>(long)numFlush*8*1024*1024)
						{
							//Flush to avoid RAM overflow
							devStream.Flush(flushToDisk: true);
							numFlush++;
						}
					}
					
				}
				
				//Flash boot sector
				devStream.Position = 0;
				devStream.Write(firstBuffer, 0, bootSectorBytesRead);
				devStream.Flush(flushToDisk: true);
				
			}
			catch (CancelException err)
			{
				break;
			}
			catch (Exception err)
			{
				errMsg = err.Message;
				Thread.Sleep(1000);
				continue;
			}
			break;
		}
		
		if (errMsg!=null)
		{
			clear(imageStream, device, devStream);
			throw new Exception(errMsg);
		}
		
		
		//Reset imageStream and device position for verifying
		imageStream.Reset();
		devStream = device.prepareDeviceForVerify();
		
		bool isOk = true;
		if (SettingsManager.Instance.Settings.verifyFlashedDevice)
		{
			isOk = VerifyDevice.verifyDevice(imageStream, devStream, bytesWritten, progress, cancelToken);
		}
		
		
		clear(imageStream, device, devStream);
		
		if (isOk == false) {
			throw new Exception("Invalid checksum of flashed device!");
		}
	}
		
	private static void clear(ImageStream imageStream, Device device, FileStream devStream) {
		imageStream.Dispose();
		device.unlockDevice();

	}
	

}
