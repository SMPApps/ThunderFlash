using System.Runtime.InteropServices;
using System.Security.Cryptography;


namespace ThunderFlash.Core;


public static class ClearPassword
{
	public static void ClearPasswordMemory(string? password)
    {
		//Safely remove archive password from memory
        ReadOnlySpan<char> charSpan = password.AsSpan();
        Span<byte> byteSpan = MemoryMarshal.AsBytes(
            MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(charSpan), charSpan.Length)
        );
        CryptographicOperations.ZeroMemory(byteSpan);
    }
}