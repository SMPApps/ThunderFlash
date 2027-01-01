using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using SharpCompress.Compressors.BZip2;
using SharpCompress.Compressors.Xz;
using SharpCompress.Readers;
using SharpCompress.Archives;


namespace ThunderFlash.Core;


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
	
	private bool webMode = false;
	private string? webTempPath = null;
	
	
	public ImageStream(string imagePath, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken)
	{
		ImagePath = imagePath;
		
		string path = imagePath;
		if (WebImage.IsUrlValid(imagePath))
		{
			this.webMode = true;
			this.webTempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")+"_"+Path.GetFileName(imagePath));
			
			WebImage.DownloadImageFromURL(imagePath, this.webTempPath, progress, cancelToken);
			
			path = webTempPath;
		}
		
		baseStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1024*1024, FileOptions.SequentialScan);
		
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
			
			Stream? firstFile = null;
			for (int i=0;i<2;i++)
			{
			
				baseStream.Position = 0;
				var options = new ReaderOptions
				{
					LeaveStreamOpen = true,
					Password = this.password,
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
				
				if (err || this.password == null && archiveReader.Entry.IsEncrypted)
				{
					this.password = UserDataManager.Instance.GetData(UserDataType.Password, "Password is required");
					if (this.password==null)
					{
						throw new CancelException("Operation canceled by user");
					}
				}
				
				break;
				
			}
			
			mainStream = firstFile;
			
        }

        //7z or Zip (get first file)
		else if ((header[0] == 0x37 && header[1] == 0x7A && header[2] == 0xBC && header[3] == 0xAF && header[4] == 0x27 && header[5] == 0x1C) ||
				(header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04))
		{
			
			for (int i=0;i<2;i++)
			{
				baseStream.Position = 0;
				var options = new ReaderOptions
				{
					LeaveStreamOpen = true,
					Password = this.password,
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
				if (err || this.password == null && archive.Entries.Any(e => e.IsEncrypted))
				{
					this.password = UserDataManager.Instance.GetData(UserDataType.Password, "Password is required");
					if (this.password==null)
					{
						throw new CancelException("Operation canceled by user");
					}
				}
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
		ClearPassword.ClearPasswordMemory(this.password);
		if (baseStream!=null)
		{
			baseStream.Dispose();
		}
		
		if (this.webMode && this.webTempPath!=null)
		{
			try
			{
				if (File.Exists(this.webTempPath))
				{
					File.Delete(this.webTempPath);
				}
			}
			catch
			{
			}
		}
	}
	
	public void Reset()
	{
		//Reset stream (compressed streams often don't supports going backward so new stream is required
		CloseMainStream();
		LoadMainStream();
	}
	
	
}