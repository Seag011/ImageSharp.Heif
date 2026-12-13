using System.Buffers.Binary;
using SixLabors.ImageSharp;

namespace ImageSharp.Heif.Interop;

internal sealed class TrackInfo
{
    public long FrameCount { get; set; }
    public int? BitDepth { get; set; }
    public int? ChromaBitDepth { get; set; }
    public HeifChromaSubsampling ChromaSubsampling { get; set; }
    public bool HasAlpha { get; set; }
}

// libheif exposes the track and decoded durations, but no visual sample count.
// Read the selected track's time-to-sample table so Identify never decompresses HEVC
// and Load never expands a repeated (possibly infinite) edit list into more frames.
internal static class SequenceTiming
{
    internal static IReadOnlyList<FrameDescriptor> Read(
        ReadOnlySpan<byte> file,
        uint trackId,
        uint timescale,
        Size size,
        int requested,
        int budget,
        CancellationToken cancellationToken,
        TrackInfo? description = null)
    {
        if (timescale == 0)
        {
            throw new InvalidImageContentException("HEIF sequence has no time scale.");
        }

        ReadOnlySpan<byte> movie = FindBox(ref file, "moov"u8);
        while (!movie.IsEmpty)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ReadOnlySpan<byte> track = FindBox(ref movie, "trak"u8);
            ReadOnlySpan<byte> header = FindBox(ref track, "tkhd"u8);
            if (header.IsEmpty || header[0] > 1)
            {
                throw new InvalidImageContentException("Invalid HEIF track header.");
            }

            int offset = header[0] == 1 ? 20 : 12;
            if (header.Length < offset + 4)
            {
                throw new InvalidImageContentException("Incomplete HEIF track header.");
            }

            if (BinaryPrimitives.ReadUInt32BigEndian(header[offset..]) != trackId)
            {
                continue;
            }

            ReadOnlySpan<byte> media = FindBox(ref track, "mdia"u8);
            ReadOnlySpan<byte> info = FindBox(ref media, "minf"u8);
            ReadOnlySpan<byte> table = FindBox(ref info, "stbl"u8);
            if (description is not null)
            {
                ReadDescription(table, description);
            }

            ReadOnlySpan<byte> timing = FindBox(ref table, "stts"u8);
            return ReadEntries(timing, timescale, size, requested, budget, cancellationToken, description);
        }

        throw new InvalidImageContentException("Missing HEIF picture track.");
    }

    private static void ReadDescription(ReadOnlySpan<byte> table, TrackInfo description)
    {
        // First visual sample entry. The HEVC configuration record carries the
        // source bit depths even when Identify does not unpack a single frame.
        ReadOnlySpan<byte> descriptions = FindBox(ref table, "stsd"u8, optional: true);
        if (descriptions.Length < 16 || BinaryPrimitives.ReadUInt32BigEndian(descriptions[4..]) == 0)
        {
            return;
        }

        ReadOnlySpan<byte> entries = descriptions[8..];
        ReadOnlySpan<byte> type = entries.Slice(4, 4);
        if (!type.SequenceEqual("hvc1"u8) && !type.SequenceEqual("hev1"u8))
        {
            return;
        }

        ReadOnlySpan<byte> entry = FindBox(ref entries, type);
        if (entry.Length < 78)
        {
            return;
        }

        ReadOnlySpan<byte> properties = entry[78..];
        ReadOnlySpan<byte> config = FindBox(ref properties, "hvcC"u8, optional: true);
        if (config.Length >= 23 && config[0] == 1)
        {
            description.BitDepth = 8 + (config[17] & 7);
            description.ChromaSubsampling = (config[16] & 3) switch
            {
                1 => HeifChromaSubsampling.Yuv420,
                2 => HeifChromaSubsampling.Yuv422,
                3 => HeifChromaSubsampling.Yuv444,
                _ => HeifChromaSubsampling.Monochrome
            };
            description.ChromaBitDepth = (config[16] & 3) == 0 ? null : 8 + (config[18] & 7);
        }
    }

    internal static TimeSpan ToDuration(uint units, uint timescale)
    {
        return TimeSpan.FromTicks(((long)units * TimeSpan.TicksPerSecond + timescale / 2) / timescale);
    }

    private static IReadOnlyList<FrameDescriptor> ReadEntries(
        ReadOnlySpan<byte> timing,
        uint timescale,
        Size size,
        int requested,
        int budget,
        CancellationToken cancellationToken,
        TrackInfo? description)
    {
        if (timing.Length < 8 || timing[0] != 0)
        {
            throw new InvalidImageContentException("Invalid HEIF time-to-sample table.");
        }

        uint entries = BinaryPrimitives.ReadUInt32BigEndian(timing[4..]);
        timing = timing[8..];
        if (entries == 0 || entries > timing.Length / 8)
        {
            throw new InvalidImageContentException("Empty or incomplete HEIF time-to-sample table.");
        }

        List<FrameDescriptor> frames = new();
        long total = 0;
        for (int i = 0; i < entries; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            uint count = BinaryPrimitives.ReadUInt32BigEndian(timing);
            uint delta = BinaryPrimitives.ReadUInt32BigEndian(timing[4..]);
            timing = timing[8..];
            if (count == 0)
            {
                throw new InvalidImageContentException("Invalid HEIF sequence sample count.");
            }

            total += count;
            int take = (int)Math.Min(count, (uint)(requested - frames.Count));
            if (take > budget - frames.Count)
            {
                throw new InvalidImageContentException("Invalid HEIF frame count or sequence exceeds MaxFrameCount or MaxPixels.");
            }

            FrameDescriptor frame = new(null, size, ToDuration(delta, timescale));
            for (int j = 0; j < take; j++)
            {
                frames.Add(frame);
            }
        }

        if (description is not null)
        {
            description.FrameCount = total;
        }

        return frames;
    }

    private static ReadOnlySpan<byte> FindBox(ref ReadOnlySpan<byte> parent, ReadOnlySpan<byte> type, bool optional = false)
    {
        while (parent.Length >= 8)
        {
            ulong length = BinaryPrimitives.ReadUInt32BigEndian(parent);
            int header = 8;
            if (length == 1 && parent.Length >= 16)
            {
                length = BinaryPrimitives.ReadUInt64BigEndian(parent[8..]);
                header = 16;
            }
            else if (length == 0)
            {
                length = (ulong)parent.Length;
            }

            if (length < (ulong)header || length > (ulong)parent.Length)
            {
                throw new InvalidImageContentException("Invalid HEIF sequence box size.");
            }

            ReadOnlySpan<byte> box = parent[..(int)length];
            parent = parent[(int)length..];
            if (box.Slice(4, 4).SequenceEqual(type))
            {
                return box[header..];
            }
        }

        if (optional)
        {
            return default;
        }

        throw new InvalidImageContentException("Missing required HEIF sequence box.");
    }
}
