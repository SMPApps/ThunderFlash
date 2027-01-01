using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;

namespace ThunderFlash.Cli;

public static class Flash
{
	public static void flashImageToDevice(FlashOptions options, bool fromGUI=false, string? pipeName = null)
	{
		IClient client;
		
		if (fromGUI && pipeName != null)
		{
			try
			{
				client = new ProcClient(pipeName);
			}
			catch (Exception err)
			{
				Console.WriteLine("Cannot connect with server: "+err.Message);
				return;
			}
		}
		else
		{
			client = new CliClient();
		}
		
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && ThunderFlash.Core.AdminRootTools.IsRunnedAsAdminRoot() == false)
		{
			client.PrintError("Admin/root permissions are required to flash device!");
			return;
		}
		
		if (client.AuthServer()==false)
		{
			Console.WriteLine("Server is not secure!");
			client.Dispose();
			return;
		}
		
		List<ThunderFlash.Core.Device> avaibleDevices = ThunderFlash.Core.DeviceTools.listDevices();
		if (!avaibleDevices.Contains(new ThunderFlash.Core.Device(options.devicePath)))
		{
			client.PrintError("Device not exist! Check avaible devices by command thunderflash list-devices");
			return;
		}
		
		
		
		if (fromGUI == false && !(options.no_warning))
		{
			if (client.GetWarning("Warning! All device data will be lost! Continue? [y/n]: ") == false)
			{
				client.PrintError("Operation canceled by user");
				return;
			}
		}
		
		
		var progressHandler = new Progress<(int percent, string operation)>(info =>
		{
			client.PrintProgress(info.operation, info.percent);
		});
		
		var cancelTokenSource = new CancellationTokenSource();
		if (fromGUI == false)
		{
			Console.CancelKeyPress += (sender, e) =>
			{
				e.Cancel = true; 
				cancelTokenSource.Cancel(); 
			};
		}
		
		
		bool error = true;
		string errMsg = "";
		
		
		client.StartListenCancel(cancelTokenSource);
		
		
		ThunderFlash.Core.UserDataManager.Instance.GetPassword = client.GetPassword;
		ThunderFlash.Core.UserDataManager.Instance.GetWarning = client.GetWarning;
		ThunderFlash.Core.UserDataManager.Instance.GetText = client.GetText;

		try
		{
			ThunderFlash.Core.FlashImage.flashImageToDevice(options.imagePath, new ThunderFlash.Core.Device(options.devicePath), progressHandler, cancelTokenSource.Token);
			error = false;
		}
		catch (Exception err)
		{
			errMsg = err.Message;
		}
		
		
		if (fromGUI == false)
		{
			Console.Write("\n");
		}
		
		client.StopListenCancel();
		
		if (error==false)
		{
			client.PrintSuccess("Image flashed into device successfully!");
		}
		else
		{
			client.PrintError(errMsg);
		}
		
		cancelTokenSource.Dispose();
		
		client.Dispose();
	}
}
