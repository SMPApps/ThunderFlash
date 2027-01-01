using System;

namespace ThunderFlash.Cli;

public interface IClient
{	
	public string? GetPassword(string text);
	public string? GetText(string text);
	public bool GetWarning(string text);
	
	public void PrintError(string text);
	public void PrintSuccess(string text);
	public void PrintProgress(string operation, int percent);
	
	public void Dispose();
	
	public void StartListenCancel(CancellationTokenSource cancelTokenSource);
	public void StopListenCancel();
	
	public bool AuthServer();
}