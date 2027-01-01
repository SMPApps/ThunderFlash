using System;
using System.IO;
using System.Text;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

using Avalonia.Threading;

using ThunderFlash.Core.ProcCommunication;

namespace ThunderFlash.GUI.Models;

public class Flasher
{
	
	public async Task<(bool error, string errMsg)> flashImageToDevice(string ImagePath, ThunderFlash.Core.Device SelectedDevice, IProgress<(int percent, string operation)> progressHandler, CancellationToken cancelToken)
	{
		
		bool error=true;
		string errMsg = "";
		
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{	
			//On Windows GUI server and CLI in background worker runned as admin
			
			ProcServer procServer;
			try
			{
				procServer = new ProcServer();
			}
			catch (Exception err)
			{
				return (true, err.Message);
			}
			
			(string path, string[] args) worker = Config.getWorkerPathArgs();
			string [] workerArgs = new string[] {"from-gui", procServer.pipeName, "flash", "--imagePath", ImagePath, "--devicePath", SelectedDevice.Path};
			(bool error, string errMsg) runWorkerResult = ThunderFlash.Core.AdminRootTools.RunProcAsAdminRoot(worker.path, [..worker.args, ..workerArgs]);
			if (runWorkerResult.error)
			{
				return (true, "Cannot run flashing worker!\n"+runWorkerResult.errMsg);
			}
			
			try
			{
				await procServer.Connect();
				
				await Task.Run(async () =>
				{
					bool end_loop = false;
					while (procServer.IsConnected())
					{
						if (end_loop == true)
						{
							break;
						}
						
						if (cancelToken.IsCancellationRequested)
						{
							//Close connection to cancel
							procServer.Dispose();
							error = true;
							errMsg = "Operation canceled by user";
							break;
						}
						
						Message? clientMsg = await procServer.Read();
						if (clientMsg!=null)
						{
							switch (clientMsg.MsgType)
							{
								case MsgType.UserDataRequired:
									if (clientMsg.UserData.HasValue)
									{
										string? data = await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync<string?>(() => ThunderFlash.Core.UserDataManager.Instance.GetDataAsync(clientMsg.UserData.Value.type, clientMsg.UserData.Value.data));
										await procServer.Write(new Message(MsgType.UserData, null, (clientMsg.UserData.Value.type, data)));
									}
									break;
								
								case MsgType.Progress:
									if (clientMsg.Progress.HasValue)
									{
										progressHandler.Report((clientMsg.Progress.Value.percent, clientMsg.Progress.Value.operation));
									}
									break;
									
									
								case MsgType.Error:
									error = true;
									errMsg = clientMsg.Text;
									end_loop = true;
									break;
								
								case MsgType.Success:
									error = false;
									errMsg = clientMsg.Text;
									end_loop = true;
									break;
									
							}
						}
						else
						{
							error = true;
							errMsg = "Worker connection error";
							break;
						}
					}
				});
				
			}
			catch (Exception err)
			{
				error = true;
				errMsg = err.Message;
			}
			finally
			{
				procServer.Dispose();
			}
			
			
		}
		else
		{
			//On Linux use UDisks2 to get root permissions
			
			try
			{
				await Task.Run(async () =>
				{
					ThunderFlash.Core.FlashImage.flashImageToDevice(ImagePath, SelectedDevice, progressHandler, cancelToken);
				});
				error = false;
				errMsg = "Image flashed into device successfully!";
			}
			catch (Exception err)
			{
				errMsg = err.Message;
			}
		}
		
		return (error, errMsg);
	}
}