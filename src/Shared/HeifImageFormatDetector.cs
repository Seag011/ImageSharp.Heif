using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using SixLabors.ImageSharp.Formats;

namespace ImageSharp.Heif;

/// <summary>Detects HEVC brands without loading native code. AVIF is deliberately excluded.</summary>
public sealed class HeifImageFormatDetector : IImageFormatDetector
{
    /// <summary>Number of header bytes requested from ImageSharp to inspect the file type box.</summary>
    public int HeaderSize => 256;

    /// <summary>Recognizes HEVC brands in the file type box and rejects AVIF brands.</summary>
    public bool TryDetectFormat(ReadOnlySpan<byte> header, [NotNullWhen(true)] out IImageFormat? format)
    {
        format = null;
        if (header.Length < 16 || BinaryPrimitives.ReadUInt32BigEndian(header.Slice(4, 4)) != 0x66747970)
        {
            return false;
        }

        ulong size = BinaryPrimitives.ReadUInt32BigEndian(header);
        int majorOffset = 8;
        if (size == 1)
        {
            if (header.Length < 24)
            {
                return false;
            }

            size = BinaryPrimitives.ReadUInt64BigEndian(header.Slice(8, 8));
            majorOffset = 16;
        }

        if (size != 0 && (size < (ulong)(majorOffset + 8) || (size - (ulong)majorOffset) % 4 != 0))
        {
            return false;
        }

        int end = size == 0 ? header.Length : (int)Math.Min(size, (ulong)header.Length);
        bool hevc = false;
        bool avif = false;
        for (int offset = majorOffset; offset <= end - 4; offset += 4)
        {
            if (offset == majorOffset + 4)
            {
                continue; // minor_version is not a brand.
            }

            uint brand = BinaryPrimitives.ReadUInt32BigEndian(header.Slice(offset, 4));
            hevc |= brand is 0x68656963 or 0x68656978 or 0x68657663 or 0x68657678;
            avif |= brand is 0x61766966 or 0x61766973;
        }

        if (!hevc || avif)
        {
            return false;
        }

        format = HeifFormat.Instance;
        return true;
    }
}
