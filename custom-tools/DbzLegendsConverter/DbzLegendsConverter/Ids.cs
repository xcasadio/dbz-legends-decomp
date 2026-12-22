using System.Security.Cryptography;
using System.Text;

namespace DbzLegendsConverter;

/// <summary>
/// Deterministic asset ids (RFC 4122 UUID v5, name-based, SHA-1), so that two runs of the converter on the same
/// input give the same ids. Same scheme as the Alundra project converter's <c>Ids.For</c>, with its own namespace.
/// </summary>
public static class Ids
{
    private static readonly Guid ProjectNamespace = new("6f1c3c2e-8d0a-4b7e-9a51-d6b2e4f0c873");

    public static Guid For(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        Span<byte> namespaceBytes = stackalloc byte[16];
        ProjectNamespace.TryWriteBytes(namespaceBytes);
        SwapGuidByteOrder(namespaceBytes);

        byte[] nameBytes = Encoding.UTF8.GetBytes(key);
        byte[] data = new byte[namespaceBytes.Length + nameBytes.Length];
        namespaceBytes.CopyTo(data);
        nameBytes.CopyTo(data.AsSpan(namespaceBytes.Length));

        byte[] hash = SHA1.HashData(data);
        byte[] result = hash[..16];

        result[6] = (byte)((result[6] & 0x0F) | 0x50); // version 5
        result[8] = (byte)((result[8] & 0x3F) | 0x80); // RFC 4122 variant

        SwapGuidByteOrder(result);
        return new Guid(result);
    }

    // Guid stores Data1/Data2/Data3 little-endian; RFC 4122 hashes the big-endian byte order.
    private static void SwapGuidByteOrder(Span<byte> guidBytes)
    {
        (guidBytes[0], guidBytes[3]) = (guidBytes[3], guidBytes[0]);
        (guidBytes[1], guidBytes[2]) = (guidBytes[2], guidBytes[1]);
        (guidBytes[4], guidBytes[5]) = (guidBytes[5], guidBytes[4]);
        (guidBytes[6], guidBytes[7]) = (guidBytes[7], guidBytes[6]);
    }
}
