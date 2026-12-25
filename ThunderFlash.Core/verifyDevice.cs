using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

namespace ThunderFlash.Core;


//Bounded stream
class BoundedStream : Stream
{
    private readonly Stream _baseStream;
    private readonly long _maxLength;
    private long _position = 0;

    public BoundedStream(Stream baseStream, long maxLength)
    {
        _baseStream = baseStream;
        _maxLength = maxLength;
    }
	
	//Read only to specified position
    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_position >= _maxLength) return 0;

        long remaining = _maxLength - _position;
        if (count > remaining) count = (int)remaining;

        int bytesRead = _baseStream.Read(buffer, offset, count);
        _position += bytesRead;
        return bytesRead;
    }

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => _maxLength;
    public override long Position { get => _position; set => throw new NotSupportedException(); }
    public override void Flush() => _baseStream.Flush();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}



public static class VerifyDevice
{
	
	//Verify device after flash (by hash)
	public static bool verifyDevice(ImageStream imageStream, FileStream devStream, long imageLength, IProgress<(int percent, string operation)> progress, CancellationToken cancelToken)
	{
		
		//Use BoundedStream to avoid random bytes at non-flashed part
		BoundedStream boundedDevStream = new BoundedStream(devStream, imageLength);
		
		long bytesRead = 0;
		
		int lastProc = -1;
		int proc=0;
		
		using var hasherDev = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		using var hasherImage = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
		
		long bufferSize = 4*1024*1024;
		byte[] buffer = new byte[bufferSize];
		
		while (bytesRead < imageLength)
		{
			if (cancelToken.IsCancellationRequested)
			{
				throw new CancelException("Operation canceled by user");
			}
			
			proc = (int)((double)(bytesRead) / imageLength * 100.0);
			if (proc!=lastProc) {
				progress.Report((proc, "Veryfing..."));
				lastProc = proc;
			}
			
			
			int imageRead = imageStream.safeRead(buffer);
			if (imageRead<=0)
			{
				break;
			}
			
			long remainingBytes = imageLength - bytesRead;
			int validBytes = (int)Math.Min(imageRead, remainingBytes);

			hasherImage.AppendData(buffer.AsSpan(0, validBytes));
			
			
			int devRead = 0;
			while (devRead < validBytes)
			{
				int r = boundedDevStream.Read(buffer, devRead, validBytes - devRead);
				if (r <= 0)
				{
					return false;
				}
				devRead += r;
			}
			
			hasherDev.AppendData(buffer.AsSpan(0, devRead));
			
			
			bytesRead += validBytes;
			
		}
		
		progress.Report((100, "Veryfing..."));
		
		return CryptographicOperations.FixedTimeEquals(hasherDev.GetHashAndReset(), hasherImage.GetHashAndReset());
		
			
	}
	
}
		