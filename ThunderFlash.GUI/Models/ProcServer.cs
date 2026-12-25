using System;
using System.IO;
using System.Text;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Runtime.Versioning;

using ThunderFlash.Core.ProcCommunication;

namespace ThunderFlash.GUI.Models;

//On Linux UDisks2 is used instead server+worker
[SupportedOSPlatform("windows")]
public class ProcServer
{
	NamedPipeServerStream? pipe;
	StreamReader? pipeReader;
	StreamWriter? pipeWriter;
	public string? pipeName;
	
	JsonSerializerOptions jsonOptions;
	
	public ProcServer()
	{
		this.pipeName = Config.getPipeName();
		
		this.jsonOptions = new JsonSerializerOptions
		{
			IncludeFields = true
		};
	}
	
	async public Task Connect()
	{
		//Enable only current user and administrators to connect with server
		var pipeSecurity = new PipeSecurity();
		var currentUser = WindowsIdentity.GetCurrent().User!;
		pipeSecurity.AddAccessRule(new PipeAccessRule(currentUser, PipeAccessRights.FullControl, AccessControlType.Allow));
		
		var adminSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
		pipeSecurity.AddAccessRule(new PipeAccessRule(adminSid, PipeAccessRights.ReadWrite, AccessControlType.Allow));
		
		this.pipe = NamedPipeServerStreamAcl.Create(this.pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous,0,0,pipeSecurity);
		
		using var cancelTimeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(Config.Timeout));
		
		try
		{
			await this.pipe.WaitForConnectionAsync(cancelTimeout.Token);
		}
		catch 
		{
			throw new Exception("Cannot connect with worker!");
		}
		
		this.pipeReader = new StreamReader(this.pipe, leaveOpen: true);
		this.pipeWriter = new StreamWriter(this.pipe, leaveOpen: true) { AutoFlush = true };
		
	}
	
	public bool IsConnected()
	{
		return this.pipe.IsConnected;
	}
	
	async public Task<Message?> Read()
	{
		Message? msg = null;
		try
		{
			var data = await this.pipeReader.ReadLineAsync();
			if (string.IsNullOrEmpty(data))
				return null;
			return JsonSerializer.Deserialize<Message>(data, jsonOptions);
		}
		catch
		{
		}
		return msg;
	}
	
	async public Task Write(Message msg)
	{
		try
		{
			await this.pipeWriter.WriteLineAsync(JsonSerializer.Serialize(msg, jsonOptions));
		}
		catch
		{
		}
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
		}
	}
	
}