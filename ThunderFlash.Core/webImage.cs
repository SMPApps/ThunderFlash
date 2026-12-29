using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Linq;
using System.IO.Enumeration;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace ThunderFlash.Core;

public class WebImage
{
	
	public static bool IsUrlValid(string? url)
	{
		if (url==null || url=="")
		{
			return true;
		}
		
		if (url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)==false && url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)==false)
		{
			return false;
		}
		
		if (ImageStream.SUPPORTED_FORMATS.Any(pattern => FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(url), ignoreCase: true))==false)
		{
			return false;
		}
		
		return true;
	}
}