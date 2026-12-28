using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using SharpCompress.Compressors.BZip2;
using SharpCompress.Compressors.Xz;
using SharpCompress.Readers;
using SharpCompress.Archives;


namespace ThunderFlash.Core;


public class PasswordRequiredException : Exception
{
	public PasswordRequiredException()
	{
	}
	
	public PasswordRequiredException(string msg)
		: base(msg)
	{
	}
	
	public PasswordRequiredException(string msg, Exception innerException)
		: base(msg, innerException)
	{
	}
}



public class WebStream : Stream
{
	private HttpClient httpClient;
    private string url;
    private int bufferSize;
    private byte[] buffer;

    private long length;
    private bool canSeek;
    private long position;

    private long bufferStart = -1;
    private int bufferCount = 0;
	
	
	public override bool CanRead => true;
    public override bool CanSeek => canSeek;
    public override bool CanWrite => false;
    public override long Length => length;
	
	public override long Position
    {
        get => position;
        set => Seek(value, SeekOrigin.Begin);
    }
	
	public override long Seek(long offset, SeekOrigin origin)
    {
        if (!this.CanSeek)
            throw new Exception("HTTP Range is not supported by server");

        long newPosition = origin switch
        {
            SeekOrigin.Begin => offset,
            SeekOrigin.Current => position + offset,
            SeekOrigin.End => length + offset,
            _ => throw new ArgumentOutOfRangeException(nameof(origin))
        };

        if (newPosition < 0 || newPosition > length)
            throw new Exception("File position out of range");

        position = newPosition;
        return position;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (position >= length || count == 0)
            return 0;

        int totalBytesRead = 0;

        while (count > 0 && position < length)
        {
            if (position < bufferStart || position >= bufferStart + bufferCount)
            {
                FillBuffer(position);
            }

            int bufferOffset = (int)(position - bufferStart);
            int availableInBuffer = bufferCount - bufferOffset;
            int bytesToCopy = Math.Min(count, availableInBuffer);

            Buffer.BlockCopy(this.buffer, bufferOffset, buffer, offset, bytesToCopy);

            position += bytesToCopy;
            offset += bytesToCopy;
            count -= bytesToCopy;
            totalBytesRead += bytesToCopy;
        }

        return totalBytesRead;
    }
	
	public override void Flush() { }
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

	
	public WebStream(string url, int bufferSize)
    {
		this.httpClient = new HttpClient();
		this.httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("ThunderFlash/"+ThunderFlash.Core.AboutProgram.AppVersion);

        this.url = url;
        this.bufferSize = bufferSize;
        this.buffer = new byte[bufferSize];
		
		Init();
    }
	
	
	private void Init()
	{
		using var request = new HttpRequestMessage(HttpMethod.Get, this.url);
		request.Headers.Range = new RangeHeaderValue(0,0);
		
		using var response = this.httpClient.Send(request, HttpCompletionOption.ResponseHeadersRead);
		response.EnsureSuccessStatusCode();
		
		if (response.StatusCode == HttpStatusCode.PartialContent && response.Content.Headers.ContentRange?.Length != null)
        {
            this.length = response.Content.Headers.ContentRange.Length.Value;
            this.canSeek = true;
        }
        else if (response.Content.Headers.ContentLength.HasValue)
        {
            this.length = response.Content.Headers.ContentLength.Value;
            this.canSeek = false;
        }
        else
        {
            throw new Exception("Server didn't return image size");
        }
	}
	
	private void FillBuffer(long startPosition)
    {
        long endPosition = Math.Min(startPosition + bufferSize - 1, length - 1);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Range = new RangeHeaderValue(startPosition, endPosition);

        using var response = httpClient.Send(request, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();

        using var networkStream = response.Content.ReadAsStream();

        int totalRead = 0;
        int expectedBytes = (int)(endPosition - startPosition + 1);

        while (totalRead < expectedBytes)
        {
            int read = networkStream.Read(buffer, totalRead, expectedBytes - totalRead);
            if (read == 0) break;
            totalRead += read;
        }

        bufferStart = startPosition;
        bufferCount = totalRead;
    }
	
	
	protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            this.httpClient?.Dispose();
        }
        base.Dispose(disposing);
    }
	
}


public class ImageStream
{
	
	public static string[] SUPPORTED_FORMATS = new[] { "*.iso", "*.img", "*.raw", "*.zip", "*.tar", "*.gz", "*.xz", "*.7z", "*.bzip2", "*.bz"};
	
	
	public string ImagePath="";
	public long TotalBytes=0;
	public long Position=0;
	
	private Stream? baseStream;
	private Stream? mainStream;
	private IArchive? archive;
	private IReader? archiveReader;
	private string? password;
	
	
	public ImageStream(string imagePath, string? password=null)
	{
		ImagePath = imagePath;
		
		this.password = password;
		
		baseStream = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1024*1024, FileOptions.SequentialScan);
		
		LoadMainStream();
	}
	
	
	private void LoadMainStream()
	{	
		baseStream.Position = 0;
		byte[] header = new byte[6];
		int readed = baseStream.Read(header, 0, 6);
		baseStream.Position = 0;
		
		if (readed < 6)
		{
			mainStream = baseStream;
		}
		
		//GZip XZ, or BZIP2
		else if ((header[0] == 0x1F && header[1] == 0x8B) ||
				 (header[0] == 0xFD && header[1] == 0x37 && header[2] == 0x7A && header[3] == 0x58 && header[4] == 0x5A && header[5] == 0x00) ||
				 (header[0] == 0x42 && header[1] == 0x5A && header[2] == 0x68))
		
        {
			baseStream.Position = 0;
			var options = new ReaderOptions
			{
				LeaveStreamOpen = true,
				Password = password,
			};
			bool err=false;
			try
			{
				archiveReader =  ReaderFactory.OpenReader(baseStream, options);
			}
			catch
			{
				err=true;
			}
			
			
			
			Stream? firstFile = null;
			
			if (archiveReader!=null)
			{
				while (archiveReader.MoveToNextEntry())
				{
					if (!archiveReader.Entry.IsDirectory)
					{
						firstFile = archiveReader.OpenEntryStream();
						break;
					}
				}
			}
			
			
			if (firstFile == null)
			{
				archiveReader.Dispose();
				baseStream.Dispose();
				throw new Exception("No files in archive!");
			}
			
			if (err || password == null && archiveReader.Entry.IsEncrypted)
			{
				throw new PasswordRequiredException("Password required");
			}
			
			mainStream = firstFile;
			
        }

        //7z or Zip (get first file)
		else if ((header[0] == 0x37 && header[1] == 0x7A && header[2] == 0xBC && header[3] == 0xAF && header[4] == 0x27 && header[5] == 0x1C) ||
				(header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04))
		{

			baseStream.Position = 0;
			var options = new ReaderOptions
			{
				LeaveStreamOpen = true,
				Password = password,
			};
			bool err=false;
			try
			{
				archive = ArchiveFactory.OpenArchive(baseStream, options);
			}
			catch
			{
				err=true;
			}
			if (err || password == null && archive.Entries.Any(e => e.IsEncrypted))
			{
				throw new PasswordRequiredException("Password required");
			}
			
			IArchiveEntry? firstFile = null;
			
			if (archive!=null)
			{				
				
				foreach (var entry in archive.Entries)
				{
					if (!entry.IsDirectory)
					{
						firstFile = entry;
					}
				}
			}
			
			if (firstFile == null)
			{
				archive.Dispose();
				baseStream.Dispose();
				throw new Exception("No files in archive!");
			}
			
			mainStream = firstFile.OpenEntryStream();
		}
		
		
		else
		{
			//No compression
			mainStream = baseStream;
		}
		

		Position = 0;
		//Total bytes (of baseStream, some compressed streams don't support it)
		TotalBytes = baseStream.Length;
		
	}
	
	public int safeRead(byte[] buffer)
	{
		//Make sure that readed data size will be correct size
		int bytesRead = 0;
		int partRead=0;
		while (bytesRead < buffer.Length)
		{
			partRead = mainStream.Read(buffer, bytesRead, buffer.Length-bytesRead);
			if (partRead == 0)
			{
				break;
			}
			bytesRead += partRead;
		}
		
		//If buffer is not full fill it by zeros
		if (bytesRead > 0 && bytesRead < buffer.Length)
		{
			int remainder = bytesRead % 4096;
			if (remainder != 0)
			{
				int alignedBytes = bytesRead + (4096 - remainder);
				if (alignedBytes <= buffer.Length)
				{
					Array.Clear(buffer, bytesRead, alignedBytes - bytesRead);
					bytesRead = alignedBytes;
				}
			}
		}
		
		//Position from baseStream (some compressed streams don't support it)
		Position = baseStream.Position;
		return bytesRead;
	}
	
	public Stream getStream()
	{
		return mainStream;
	}
	
	
	private void CloseMainStream()
	{
		//Close mainStream (and archive if is opened), but leave baseStream opened
		if (mainStream!=baseStream && mainStream != null)
		{
			//If mainStream == baseStream, leave it opened (it will be handled by another method)
			mainStream.Dispose();
		}
		if (archive!=null)
		{
			archive.Dispose();
		}
		if (archiveReader!=null)
		{
			archiveReader.Dispose();
		}
	}
	
	
	public void Dispose()
	{
		//Close everything
		CloseMainStream();
		ClearPassword.ClearPasswordMemory(password);
		if (baseStream!=null)
		{
			baseStream.Dispose();
		}
	}
	
	public void Reset()
	{
		//Reset stream (compressed streams often don't supports going backward so new stream is required
		CloseMainStream();
		LoadMainStream();
	}
	
	
}