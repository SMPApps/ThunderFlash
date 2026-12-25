using System;
using System.IO;
using System.Text;
using System.IO.Pipes;
using System.Text.Json;
using System.Runtime.InteropServices;

namespace ThunderFlash.Core.ProcCommunication;


public enum MsgType
{
	//client -> server
	Progress,
	PasswordRequired,
	Success,
	Error,
	Warning,
	
	//server -> client
	Password,
	WarningResponse
}


public record Message(
	MsgType MsgType,
	(string operation, int percent)? Progress = null,
	string? Password = null,
	string? Text = null,
	bool? WarningResponse = null
);


public static class Config
{
	public const int Timeout = 5000;
	
	public static string getPipeName()
	{
		string pipeName = "ThunderFlash_"+Guid.NewGuid().ToString();
		return pipeName;
	}
	
	public static (string path, string[] args) getWorkerPathArgs()
	{
		
		string[] args = new string[] {};
		
		string workerPath = Path.Combine(AppContext.BaseDirectory, "thunderflash");
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			workerPath += ".exe";
		}

#if DEBUG
		workerPath = "dotnet";
		args = new string[] {"run", "--project", "ThunderFlash.CLI"};
#endif
		
		return (workerPath, args);
	}
	
}
