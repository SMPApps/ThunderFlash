using System;

namespace ThunderFlash.Cli;

public interface IClient
{	
	public string GetPassword();
	public void PrintError(string text);
	public bool PrintWarning(string text);
	public void PrintSuccess(string text);
	public void PrintProgress(string operation, int percent);
	public void Dispose();
	
	public void StartListenCancel(CancellationTokenSource cancelTokenSource);
	public void StopListenCancel();
	
	public bool AuthServer();
}