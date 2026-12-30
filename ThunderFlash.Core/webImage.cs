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
using System.Security.Cryptography;
using System.Text.RegularExpressions;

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
		
		IncrementalHash? hasher = null;
		if (ThunderFlash.Core.SettingsManager.Instance.Settings.verifyWebImage)
		{
			hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		}
		
		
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
			}
			else
			{
				//If totalBytes is not known simulate in-determinate progress bar
				proc = (int)((totalRead%10+1)*10);
			}
			if (proc!=lastProc) {
				progress.Report((proc, "Downloading image..."));
				lastProc = proc;
			}
			
			if (hasher!=null)
			{
				hasher.AppendData(buffer,0,bytesRead);
			}
			
		}
		
		
		if (hasher!=null)
		{
			progress.Report((0, "Getting checksum from server..."));
			
			string? serverHash = getCheckSumFromServer(client, url, progress, cancelToken);
			
			if (serverHash==null)
			{
				if (ThunderFlash.Core.SettingsManager.Instance.Settings.askForUserForCheckSum == false)
				{
					hasher.Dispose();
					return;
				}
				
			}
			
			byte[] hashBytes = hasher.GetHashAndReset();
			string hash = Convert.ToHexString(hashBytes);
			
			if (string.Equals(hash, serverHash, StringComparison.OrdinalIgnoreCase)==false)
			{
				hasher.Dispose();
				throw new Exception("Invalid checksum of downloaded device image!");
			}
			
			hasher.Dispose();
		}
	}
	
	
	private static string? getCheckSumFromServer(HttpClient client, string url, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken)
	{
		Uri uri = new Uri(url);
		string directoryUrl = new Uri(uri, ".").ToString();
		string imageName = Path.GetFileName(uri.LocalPath);
		
		List<string> candidateCheckSumsUrls = new List<string>
		{
			$"{url}.sha256",
			$"{url}.sha256sum",
			$"{directoryUrl}SHA256SUMS",
			$"{directoryUrl}sha256sums.txt",
			$"{directoryUrl}sha256sum.txt",
			$"{directoryUrl}checksums.txt"
		};
		
		
		int counter=0;
		foreach (string checkSumUrl in candidateCheckSumsUrls)
		{
			counter++;
			using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
			
			if (cancelToken.IsCancellationRequested)
			{
				throw new CancelException("Operation canceled by user");
			}
			
			progress.Report(((int)(((double)counter/candidateCheckSumsUrls.Count)*100.0), "Getting checksum from server..."));
		
			try
			{
				using var request = new HttpRequestMessage(HttpMethod.Get, checkSumUrl);
				using var response = client.Send(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);
				
				if (!response.IsSuccessStatusCode)
				{
					continue;
				}

				if (response.Content.Headers.ContentLength > 1024 * 1024)
				{
					continue;
				}
				
				using var stream = response.Content.ReadAsStream(cts.Token);
				using var reader = new StreamReader(stream);
				string content = reader.ReadToEnd();

				string? extractedHash = getCheckSumFromServerFile(content, imageName);
				if (extractedHash!=null)
				{
					return extractedHash;
				}
			}
			catch (Exception err)
			{
			}
		}
		return null;
		
	}
	
	private static string? getCheckSumFromServerFile(string content, string imageName)
	{
		var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

		if (lines.Length == 1)
		{
			var match = Regex.Match(lines[0], "[a-fA-F0-9]{64}");
			if (match.Success)
			{
				return match.Value.ToLowerInvariant().Trim();
			}
		}

		foreach (var line in lines)
		{
			if (line.Contains(imageName, StringComparison.OrdinalIgnoreCase))
			{
				var match = Regex.Match(line, "[a-fA-F0-9]{64}");
				if (match.Success)
				{
					return match.Value.ToLowerInvariant().Trim();
				}
			}
		}

		return null;
	}
	
}