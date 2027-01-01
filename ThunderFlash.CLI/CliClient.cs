using System;
using System.IO;
using System.Text;

namespace ThunderFlash.Cli;

public class CliClient : IClient
{
	
	public CliClient()
	{
	}
	
	public string? GetPassword(string text)
	{
		Console.WriteLine(text);
		
		StringBuilder password = new StringBuilder();
		
		ConsoleKeyInfo key;
		
		do
		{
			key = Console.ReadKey(true);
			if (key.Key == ConsoleKey.Backspace && password.Length > 0)
			{
				password.Remove(password.Length-1,1);
				Console.Write("\b \b");
			}
			else if (!char.IsControl(key.KeyChar))
			{
				password.Append(key.KeyChar);
				Console.Write("*");
			}
		}
		while (key.Key != ConsoleKey.Enter);
		
		return password.ToString();
	}
	
	public bool GetWarning(string text)
	{
		Console.ForegroundColor = ConsoleColor.Yellow;
		Console.WriteLine(text);
		Console.ResetColor();
		
		return (Console.ReadLine() == "y");
		
	}
	
	public string? GetText(string text)
	{
		Console.ResetColor();
		Console.WriteLine(text);
		return Console.ReadLine();
	}
	
	
	public void PrintError(string text)
	{
		Console.ForegroundColor = ConsoleColor.Red;
		Console.WriteLine(text);
		Console.ResetColor();
	}
	
	
	public void PrintSuccess(string text)
	{
		Console.ForegroundColor = ConsoleColor.Green;
		Console.WriteLine(text);
		Console.ResetColor();
	}
	
	public void PrintProgress(string operation, int percent)
	{
		Console.Write(("\r"+operation+" "+percent.ToString()+"%").PadRight(Console.WindowWidth-1));
	}
	
	
	public void StartListenCancel(CancellationTokenSource cancelTokenSource)
	{
		//To cancel in console mode just press CTRL+C, it throws exception and interrputs automatically
	}
	
	public void StopListenCancel()
	{
	}
	
	public bool AuthServer()
	{
		//cant check console is runned by human (and is human hacking or not) or gui-symulating bot
		return true;
	}
	
	public void Dispose()
	{
	}
}
