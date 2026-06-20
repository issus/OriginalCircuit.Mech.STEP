using System.Buffers.Binary;
using System.IO.Compression;

namespace OriginalCircuit.Mech.STEP.Render;

/// <summary>
/// A minimal, dependency-free PNG encoder (8-bit RGBA). PNG's IDAT is zlib-wrapped DEFLATE; the
/// DEFLATE comes from the BCL <see cref="DeflateStream"/> (pure managed) and the zlib header,
/// Adler-32 and chunk CRC-32 are written here.
/// </summary>
internal static class PngEncoder
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static byte[] Encode(Image image)
    {
        using var ms = new MemoryStream();
        ms.Write(Signature);

        // IHDR: width, height, bit depth 8, colour type 6 (RGBA), no interlace.
        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0), image.Width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), image.Height);
        ihdr[8] = 8;  // bit depth
        ihdr[9] = 6;  // colour type RGBA
        WriteChunk(ms, "IHDR", ihdr);

        WriteChunk(ms, "IDAT", BuildIdat(image));
        WriteChunk(ms, "IEND", []);
        return ms.ToArray();
    }

    private static byte[] BuildIdat(Image image)
    {
        // Raw stream: each scanline prefixed by a filter byte (0 = none).
        int stride = image.Width * 4;
        var raw = new byte[image.Height * (stride + 1)];
        int src = 0, dst = 0;
        for (int y = 0; y < image.Height; y++)
        {
            raw[dst++] = 0; // filter: none
            Array.Copy(image.Pixels, src, raw, dst, stride);
            src += stride;
            dst += stride;
        }

        // zlib container: 0x78 0x9C header, DEFLATE body, big-endian Adler-32 trailer.
        using var compressed = new MemoryStream();
        compressed.WriteByte(0x78);
        compressed.WriteByte(0x9C);
        using (var deflate = new DeflateStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            deflate.Write(raw, 0, raw.Length);
        }

        Span<byte> adler = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(adler, Adler32(raw));
        compressed.Write(adler);
        return compressed.ToArray();
    }

    private static void WriteChunk(Stream output, string type, byte[] data)
    {
        Span<byte> len = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(len, data.Length);
        output.Write(len);

        byte[] typeBytes = [(byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3]];
        output.Write(typeBytes);
        output.Write(data);

        uint crc = Crc32(typeBytes, data);
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        output.Write(crcBytes);
    }

    private static uint Adler32(byte[] data)
    {
        const uint mod = 65521;
        uint a = 1, b = 0;
        foreach (byte t in data)
        {
            a = (a + t) % mod;
            b = (b + a) % mod;
        }

        return (b << 16) | a;
    }

    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }

    private static uint Crc32(byte[] type, byte[] data)
    {
        uint c = 0xFFFFFFFF;
        foreach (byte t in type)
        {
            c = CrcTable[(c ^ t) & 0xFF] ^ (c >> 8);
        }

        foreach (byte t in data)
        {
            c = CrcTable[(c ^ t) & 0xFF] ^ (c >> 8);
        }

        return c ^ 0xFFFFFFFF;
    }
}
