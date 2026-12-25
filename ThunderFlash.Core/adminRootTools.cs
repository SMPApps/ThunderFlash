using System;
using System.Linq;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;


namespace ThunderFlash.Core;

//This class ensures that app is runned with admin/root permissions (that are required for flashing)
public static class AdminRootTools
{
	
	//needed for check if app is runned as root on Linux
	[DllImport("libc")]
    private static extern uint geteuid();
	
	public static bool IsRunnedAsAdminRoot()
	{
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            WindowsPrincipal principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
		}
		else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			return geteuid() == 0;
		}
		return false;
	}
	
	
	public static (bool error, string errMsg) RunProcAsAdminRoot(string path, string[] args, bool guiMode=true)
	{
		
		ProcessStartInfo procInfo = new ProcessStartInfo();
		
		if (path.Count(' ') > 0)
		{
			path = "\""+path+"\"";
		}
		
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			procInfo.FileName = path;
			procInfo.Arguments = args[0];
			foreach (string arg in args[1..])
			{
				if (arg.Count(' ') == 0)
				{	
					procInfo.Arguments += " "+arg;
				}
				else 
				{
					procInfo.Arguments += " \""+arg+"\"";
				}
			}
			procInfo.UseShellExecute = true;
			procInfo.Verb = "runas";
#if !DEBUG
			procInfo.WindowStyle = ProcessWindowStyle.Hidden;
#endif

		}
		else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			procInfo.UseShellExecute = false;
			if (guiMode)
			{
				procInfo.FileName = "pkexec";
				
                //pkexec clears enviroment variables
				procInfo.ArgumentList.Add("env");
                string? display = Environment.GetEnvironmentVariable("DISPLAY");
                string? wayland = Environment.GetEnvironmentVariable("WAYLAND_DISPLAY");
                string? xauth = Environment.GetEnvironmentVariable("XAUTHORITY");
                string? runtimeDir = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");

                if (!string.IsNullOrEmpty(display)) procInfo.ArgumentList.Add($"DISPLAY={display}");
                if (!string.IsNullOrEmpty(wayland)) procInfo.ArgumentList.Add($"WAYLAND_DISPLAY={wayland}");
                if (!string.IsNullOrEmpty(xauth)) procInfo.ArgumentList.Add($"XAUTHORITY={xauth}");
                if (!string.IsNullOrEmpty(runtimeDir)) procInfo.ArgumentList.Add($"XDG_RUNTIME_DIR={runtimeDir}");
				
			}
			else
			{
				procInfo.FileName = "sudo";
			}
			
			procInfo.ArgumentList.Add(path);
			
			foreach (string arg in args)
			{
				if (arg.Count(' ') == 0)
				{	
					procInfo.Arguments += " "+arg;
				}
				else 
				{
					procInfo.Arguments += " \""+arg+"\"";
				}
			}
			
			
		}
		else
		{
			return (true, "Unsupported platform");
		}
		
		
		
		try
		{ 
			using Process? proc = Process.Start(procInfo);
			
			if (proc != null && RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
			{
				//Wait until user end typing password
				proc.WaitForExit();
				if (proc.ExitCode != 0)
                    return (true, "Process exited with error code:\n"+proc.ExitCode.ToString());

			}
			return (false, "Success");
		}
		catch (Exception err)
		{
			return (true, err.Message);
		}
		
		
	}

	
}