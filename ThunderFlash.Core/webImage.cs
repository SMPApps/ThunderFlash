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
		client.Timeout = TimeSpan.FromSeconds(15);
		
		//For mirror links
		string targetUrl = url;
		//Internet connection may be unstable
        int maxRetries = 5;
        int attempt = 0;

        progress.Report((0, "Getting information from server..."));
		
        while (true)
        {
            if (cancelToken.IsCancellationRequested)
                throw new CancelException("Operation canceled by user");

            try
            {
                long existingBytes = File.Exists(targetPath) ? new FileInfo(targetPath).Length : 0;
                using var request = new HttpRequestMessage(HttpMethod.Get, url);

                if (existingBytes > 0)
                    request.Headers.Range = new RangeHeaderValue(existingBytes, null);

                using var response = client.Send(request, HttpCompletionOption.ResponseHeadersRead, cancelToken);


                if (response.RequestMessage?.RequestUri != null)
				{
					//This was mirror link, save targetUrl
                    targetUrl = response.RequestMessage.RequestUri.ToString();
				}

                if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable)
				{
                    break;
				}

                if (response.StatusCode == HttpStatusCode.OK && existingBytes > 0)
				{
                    existingBytes = 0;
				}

                response.EnsureSuccessStatusCode();

                long? contentLength = response.Content.Headers.ContentLength;
                long totalBytes = existingBytes + (contentLength ?? 0);

                using var networkStream = response.Content.ReadAsStream(cancelToken);
				
                using var fileStream = new FileStream(
                    targetPath,
                    existingBytes > 0 ? FileMode.Append : FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    options: FileOptions.SequentialScan);

                byte[] buffer = new byte[81920];
                long totalRead = existingBytes;
                int bytesRead;
                int lastProc = -1;
				int proc = 0;

                while ((bytesRead = networkStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (cancelToken.IsCancellationRequested)
                        throw new CancelException("Operation canceled by user");

                    fileStream.Write(buffer, 0, bytesRead);
                    totalRead += bytesRead;

                    if (totalBytes > 0)
					{
						proc = (int)((double)totalRead / totalBytes * 100.0);
					}
					else
					{
						//If totalBytes is not known simulate in-determinate progress bar
						proc = (int)((totalRead%10+1)*10);
					}

                    if (proc != lastProc)
                    {
                        progress.Report((proc, "Downloading image..."));
                        lastProc = proc;
                    }
                }

                break;
			}
			catch (CancelException)
            {
                throw;
            }
            catch (OperationCanceledException) when (cancelToken.IsCancellationRequested)
            {
                throw new CancelException("Operation canceled by user");
            }
            catch (Exception) when (attempt < maxRetries)
            {
                attempt++;
                progress.Report((0, $"Connection lost! Retrying ({attempt}/{maxRetries})..."));
                Thread.Sleep(2000);
            }
			
		}
		
		if (ThunderFlash.Core.SettingsManager.Instance.Settings.verifyWebImage)
		{
			using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
			
			progress.Report((0, "Getting checksum from server..."));
			
			
			string? serverHash = getCheckSumFromServer(client, targetUrl, progress, cancelToken);
			
			if (serverHash==null)
			{
				if (ThunderFlash.Core.SettingsManager.Instance.Settings.askForUserForCheckSum == false)
				{
					serverHash = UserDataManager.Instance.GetData(UserDataType.Text, "Type checksum of this file (check download section of site)");
				}
				if (serverHash==null)
				{
					throw new CancelException("Operation canceled by user");
				}
			}
			
			progress.Report((0, "Verifying downloaded image checksum..."));
			string imageHash = getDownloadedImageHash(targetPath, serverHash.Length, progress, cancelToken);

			
			if (string.Equals(imageHash, serverHash, StringComparison.OrdinalIgnoreCase)==false)
			{
				throw new Exception("Invalid checksum of downloaded device image!");
			}
		}
		
	}
	
	private static string getDownloadedImageHash(string filePath, int expectedHashLength, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken)
    {
        using HashAlgorithm hasher = expectedHashLength switch
        {
            32 => MD5.Create(),
            40 => SHA1.Create(),
            128 => SHA512.Create(),
            _ => SHA256.Create()
        };

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.SequentialScan);
        byte[] buffer = new byte[81920];
        long totalBytes = stream.Length;
        long totalRead = 0;
        int bytesRead;
        int lastProc = -1;
		int proc = 0;

        while ((bytesRead = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (cancelToken.IsCancellationRequested)
                throw new CancelException("Operation canceled by user");

            hasher.TransformBlock(buffer, 0, bytesRead, null, 0);
            totalRead += bytesRead;

            proc = totalBytes > 0 ? (int)((double)totalRead / totalBytes * 100.0) : 0;
            if (proc != lastProc)
            {
                progress.Report((proc, "Verifying downloaded image checksum..."));
                lastProc = proc;
            }
        }

        hasher.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return Convert.ToHexString(hasher.Hash!);
    }
	
	
	private static string? getCheckSumFromServer(HttpClient client, string url, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken)
    {
        Uri uri = new Uri(url);
        string directoryUrl = new Uri(uri, ".").ToString();
        string imageName = Path.GetFileName(uri.LocalPath);

        List<string> candidateCheckSumsUrls = new()
        {
            $"{url}.sha256",
			$"{url}.sha256.txt",
			$"{url}.sha256sum",
			$"{url}.sha512",
			$"{url}.sha512.txt",
			$"{url}.md5",
			$"{url}.md5.txt",
			$"{url}.sha1",
			$"{url}.sha1.txt",
			$"{url}.checksums",
			$"{directoryUrl}SHA256SUMS",
			$"{directoryUrl}SHA512SUMS",
			$"{directoryUrl}MD5SUMS",
			$"{directoryUrl}sha256sums.txt",
			$"{directoryUrl}sha256sum.txt",
			$"{directoryUrl}sha256checksums",
			$"{directoryUrl}checksums.txt",
			$"{directoryUrl}{uri.Host.Replace("www.", "")}.checksums"
        };

        int counter = 0;
        foreach (string checkSumUrl in candidateCheckSumsUrls)
        {
            counter++;
            if (cancelToken.IsCancellationRequested)
                throw new CancelException("Operation canceled by user");

            progress.Report(((int)((double)counter / candidateCheckSumsUrls.Count * 100.0), "Getting checksum from server..."));

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancelToken);
                cts.CancelAfter(TimeSpan.FromSeconds(5));

                using var request = new HttpRequestMessage(HttpMethod.Get, checkSumUrl);
                using var response = client.Send(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);

                if (!response.IsSuccessStatusCode) 
				{
					continue;
				}
				
                if (response.Content.Headers.ContentLength > 1024 * 1024) 
				{
					//Some servers provides for unknown url default one - (for this app it is often big device image)
					continue;
				}

                using var stream = response.Content.ReadAsStream(cts.Token);
                using var reader = new StreamReader(stream);
                string content = reader.ReadToEnd();

                string? extractedHash = getCheckSumFromServerFile(content, imageName);
                if (extractedHash != null)
                    return extractedHash;
            }
            catch (CancelException) 
			{ 
				throw; 
			}
            catch 
			{ 
			}
        }

        return null;
    }
	
	
	private static string? getCheckSumFromServerFile(string content, string imageName)
	{
		var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		
		string pattern = @"\b([a-fA-F0-9]{128}|[a-fA-F0-9]{64}|[a-fA-F0-9]{40}|[a-fA-F0-9]{32})\b";

		if (lines.Length == 1)
		{
			var match = Regex.Match(lines[0], pattern);
			if (match.Success)
			{
				return match.Value.ToLowerInvariant().Trim();
			}
		}

		foreach (var line in lines)
		{
			if (line.Contains(imageName, StringComparison.OrdinalIgnoreCase))
			{
				var match = Regex.Match(line, pattern);
				if (match.Success)
				{
					return match.Value.ToLowerInvariant().Trim();
				}
			}
		}

		return null;
	}
	
}