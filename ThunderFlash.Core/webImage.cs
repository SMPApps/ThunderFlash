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
		
		if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
		{
			return false;
		}
		if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
		{
			return false;
		}
		string fileName = Path.GetFileName(uri.AbsolutePath);
		
		if (ImageStream.SUPPORTED_FORMATS.Any(pattern => FileSystemName.MatchesSimpleExpression(pattern, fileName, ignoreCase: true))==false)
		{
			return false;
		}
		
		return true;
	}
	
	
	public static void DownloadImageFromURL(string url, string targetPath, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken)
	{
		using var client = new HttpClient();
		client.DefaultRequestHeaders.UserAgent.ParseAdd("ThunderFlash/"+AboutProgram.AppVersion);
		
		using var request = new HttpRequestMessage(HttpMethod.Get, url);
		
		progress.Report((0, "Getting information from server..."));
		using var response = client.Send(request, HttpCompletionOption.ResponseHeadersRead, cancelToken);
		response.EnsureSuccessStatusCode();
		
		long? totalBytes = response.Content.Headers.ContentLength;
		
		using var networkStream = response.Content.ReadAsStream(cancelToken);
		using var fileStream = new FileStream(targetPath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 0, options: FileOptions.SequentialScan);
		
		byte[] buffer = new byte[81920]; 
		long totalRead = 0;
		int bytesRead;
		
		int lastProc = -1;
		int proc=0;
		
		while ((bytesRead = networkStream.Read(buffer, 0, buffer.Length)) > 0)
		{
			
			if (cancelToken.IsCancellationRequested)
			{
				throw new CancelException("Operation canceled by user");
			}
			
			fileStream.Write(buffer, 0, bytesRead);
			totalRead += bytesRead;

			if (totalBytes.HasValue && totalBytes.Value > 0)
			{
				proc = (int)((double)totalRead / totalBytes.Value * 100.0);
				if (proc!=lastProc) {
					progress.Report((proc, "Downloading image..."));
					lastProc = proc;
				}
			}
		}
		
		progress.Report((100, "Downloading image..."));
	}
}