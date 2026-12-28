using System;
using System.Threading;
using System.Reflection;
using System.Linq;

namespace ThunderFlash.Core;

public static class AboutProgram
{
	private static readonly Assembly assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();

	private static readonly string _projVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
	public static readonly string AppVersion = _projVersion?.Split('+')[0] ?? assembly.GetName().Version?.ToString(3) ?? "1.0.0";
	
	public static readonly string AppAuthor = assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company ?? "";
	
	public static readonly string AppCopyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>()?.Copyright ?? "© 2026";
	
	public static readonly string AppDescription = assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description ?? "";
	
	public static readonly string AppLibs = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
						  .FirstOrDefault(m => m.Key == "UsedLibs")?.Value 
				  ?? "";
				  
	
	public static readonly string RepoUrl = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
						  .FirstOrDefault(m => m.Key == "RepositoryUrl")?.Value 
				  ?? "https://github.com/SMPApps/ThunderFlash";
}