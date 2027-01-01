using System;
using System.IO;
using System.Text;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

using ThunderFlash.Core;
using ThunderFlash.Core.ProcCommunication;


namespace ThunderFlash.Cli;

public class ProcClient : IClient
{
	NamedPipeClientStream? pipe;
	StreamReader? pipeReader;
	StreamWriter? pipeWriter;
	public string? pipeName;
	
	JsonSerializerOptions jsonOptions;
	
	CancellationTokenSource? listenCancelTokenSource;
	
	//For security
	[DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint serverProcessId);
	
	public ProcClient(string _pipeName)
	{
		this.pipeName = _pipeName;
		this.pipe = new NamedPipeClientStream(".", this.pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
		pipe.Connect(Config.Timeout);
		
		this.pipeReader = new StreamReader(pipe, leaveOpen: true);
		this.pipeWriter = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
		
		if (this.pipe.IsConnected==false)
		{
			throw new Exception("No cannot connect with server!");
		}
		
		this.jsonOptions = new JsonSerializerOptions
		{
			IncludeFields = true
		};
		
		
	}
	
	private Message? Read()
	{
		Message? msg = null;
		using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
		try
		{
			var data = this.pipeReader.ReadLineAsync(timeout.Token).GetAwaiter().GetResult();
			msg = JsonSerializer.Deserialize<Message>(data!, jsonOptions);
		}
		catch
		{
		}
		return msg;
	}
	
	private void Write(Message msg)
	{
		try
		{
			this.pipeWriter.WriteLine(JsonSerializer.Serialize(msg, jsonOptions));
		}
		catch
		{
		}
	}
	
	
	public string? GetPassword(string text)
	{
		StopListenCancel();
		Write(new Message(MsgType.UserDataRequired, null, (UserDataType.Password, text), null));
		Message msg = Read();
		StartListenCancel(this.listenCancelTokenSource);
		if (msg == null)
		{
			return null;
		}
		if (msg.MsgType == MsgType.UserData && msg.UserData.HasValue)
		{
			return msg.UserData.Value.data;
		}
		return null;
	}
	
	public bool GetWarning(string text)
	{
		StopListenCancel();
		Write(new Message(MsgType.UserDataRequired, null, (UserDataType.Warning, text), null));
		Message msg = Read();
		StartListenCancel(this.listenCancelTokenSource);
		if (msg == null)
		{
			return false;
		}
		if (msg.MsgType == MsgType.UserData && msg.UserData.HasValue)
		{
			return msg.UserData.Value.data==(true).ToString();
		}
		return false;
	}
	
	public string? GetText(string text)
	{
		StopListenCancel();
		Write(new Message(MsgType.UserDataRequired, null, (UserDataType.Text, text), null));
		Message msg = Read();
		StartListenCancel(this.listenCancelTokenSource);
		if (msg == null)
		{
			return null;
		}
		if (msg.MsgType == MsgType.UserData && msg.UserData.HasValue)
		{
			return msg.UserData.Value.data;
		}
		return null;
	}
	
	
	
	public void PrintError(string text)
	{
		Write(new Message(MsgType.Error, null, null, text));
	}
	
	
	public void PrintSuccess(string text)
	{
		Write(new Message(MsgType.Success, null, null, text));
	}
	
	public void PrintProgress(string operation, int percent)
	{
		Write(new Message(MsgType.Progress, (operation, percent)));
	}
	

	
	public void StartListenCancel(CancellationTokenSource cancelTokenSource)
	{
		if (this.listenCancelTokenSource != null)
		{
			StopListenCancel();
		}
		
		this.listenCancelTokenSource = new CancellationTokenSource();
		
		Task.Run(() => 
		{
			byte[] buffer = new byte[1];
			int bytesRead=0;

			try
			{
				bytesRead = this.pipe.ReadAsync(buffer, 0, 1, this.listenCancelTokenSource.Token).GetAwaiter().GetResult();
				if (bytesRead==0)
				{
					cancelTokenSource.Cancel();
				}
			}
			catch (OperationCanceledException)
			{
			}
			catch
			{
				cancelTokenSource.Cancel();
			}
			
		});
	}
	
	public void StopListenCancel()
	{
		if (this.listenCancelTokenSource == null)
		{
			return;
		}
		this.listenCancelTokenSource.Cancel();
		this.listenCancelTokenSource.Dispose();
		this.listenCancelTokenSource = null;
	}
	
	public void Dispose()
	{
		try
		{
			if (this.pipeReader != null)
			{
				this.pipeReader.Dispose();
			}
			if (this.pipeWriter != null)
			{
				this.pipeWriter.Dispose();
			}
			if (this.pipe != null)
			{
				this.pipe.Dispose();
			}
		}
		catch
		{
			//Errors may occur on cancel so ignore it
		}
	}
	
	public bool AuthServer()
	{
		//Ensure that server is a ThunderFlash not virus that is trying to flash system disk
		
#if DEBUG
		//In debug mode dont auth server
		return true;
#endif
		
		if (!OperatingSystem.IsWindows())
			//On Linux UDisks2 is used instead server+worker
            return true;
		
		if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle, out uint serverPid))
		{
            return false;
		}
		
		try
		{
			using var serverProcess = Process.GetProcessById((int)serverPid);
            
            string? actualServerPath = serverProcess.MainModule?.FileName;
            if (string.IsNullOrEmpty(actualServerPath))
                return false;

            string expectedServerPath = Path.Combine(AppContext.BaseDirectory, "thunderflashgui.exe");

            return string.Equals(
                Path.GetFullPath(actualServerPath),
                Path.GetFullPath(expectedServerPath),
                StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
	}
	
	
}