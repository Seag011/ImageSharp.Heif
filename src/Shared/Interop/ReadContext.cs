using System.Buffers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;

namespace ImageSharp.Heif.Interop;

internal readonly record struct FrameDescriptor(uint? ItemId, Size Size, TimeSpan Duration)
{
    public ushort Orientation { get; init; } = 1;
    public bool HasContainerOrientation { get; init; }
    public ExifProfile? Exif { get; init; }
    public Size DecodedSize => Orientation >= 5 ? new Size(Size.Height, Size.Width) : Size;
}

internal sealed class ReadContext : IDisposable
{
    private MemoryHandle pinned;
    private HeifHandle Context { get; }
    public HeifHandle? Track { get; }
    public uint Timescale { get; }
    public uint RepeatCount { get; } = 1;
    public Size Canvas { get; }
    public IReadOnlyList<FrameDescriptor> Frames { get; }

    public uint? PrimaryItemId { get; private set; }
    public long SourceFrameCount { get; private set; }
    public int RemainingMetadataBytes { get; private set; }
    public TrackInfo TrackInfo { get; } = new();

    public unsafe ReadContext(ReadOnlyMemory<byte> data, HeifDecoderOptions limits, CancellationToken cancellationToken)
    {
        HeifRuntime.EnsureInitialized();
        Context = new HeifHandle(NativeMethods.heif_context_alloc(), HandleKind.Context);
        try
        {
            IntPtr address = NativeMethods.heif_context_get_security_limits(Context);
            ref SecurityLimits native = ref *(SecurityLimits*)address;
            native.MaxImageSizePixels = Math.Min(native.MaxImageSizePixels, (ulong)limits.MaxPixels);
            native.MaxColorProfileSize = Math.Min(native.MaxColorProfileSize, (uint)limits.MaxMetadataBytes);
            native.MaxMemoryBlockSize = Math.Min(native.MaxMemoryBlockSize, (ulong)limits.MaxNativeMemoryBytes);
            native.MaxTotalMemory = native.MaxTotalMemory == 0
                ? (ulong)limits.MaxNativeMemoryBytes
                : Math.Min(native.MaxTotalMemory, (ulong)limits.MaxNativeMemoryBytes);

            // libheif borrows the input until the context is released. Leave unused capacity outside the file.
            pinned = data.Pin();
            NativeMethods.heif_context_read_from_memory_without_copy(
                Context,
                (IntPtr)pinned.Pointer,
                (UIntPtr)data.Length,
                IntPtr.Zero).ThrowIfError("Read HEIF");

            cancellationToken.ThrowIfCancellationRequested();
            int requested = (int)Math.Clamp(limits.GeneralOptions.MaxFrames, 1u, int.MaxValue);
            RemainingMetadataBytes = limits.MaxMetadataBytes;
            uint trackId = 0;
            if (limits.Mode != HeifDecodingMode.Collection && !limits.ItemId.HasValue)
            {
                Track = FindPictureTrack(out trackId);
            }

            if (Track is null && limits.Mode == HeifDecodingMode.Sequence)
            {
                throw new InvalidImageContentException("The HEIF file contains no picture sequence.");
            }

            if (Track is null)
            {
                Frames = ReadItems(requested, limits, cancellationToken);
                Canvas = new Size(Frames.Max(f => f.Size.Width), Frames.Max(f => f.Size.Height));
                ValidateDimensions(Canvas.Width, Canvas.Height, limits.MaxPixels / Frames.Count);
            }
            else
            {
                NativeMethods.heif_track_get_image_resolution(Track, out ushort width, out ushort height).ThrowIfError("Read HEIF track size");
                ValidateDimensions(width, height, limits.MaxPixels);
                Canvas = new Size(width, height);
                Timescale = NativeMethods.heif_track_get_timescale(Track);
                uint repetitions = NativeMethods.heif_track_get_number_of_repetitions(Track);
                RepeatCount = repetitions == uint.MaxValue ? 0 : Math.Max(1u, repetitions);
                int budget = (int)Math.Min(limits.MaxFrameCount, limits.MaxPixels / ((long)width * height));
                Frames = SequenceTiming.Read(data.Span, trackId, Timescale, Canvas, requested, budget, cancellationToken, TrackInfo);
                SourceFrameCount = TrackInfo.FrameCount;
                TrackInfo.HasAlpha = NativeMethods.heif_track_has_alpha_channel(Track) != 0;
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        Track?.Dispose();
        Context.Dispose();
        pinned.Dispose();
    }

    public HeifHandle OpenItem(uint id)
    {
        NativeMethods.heif_context_get_image_handle(Context, id, out IntPtr handle).ThrowIfError("Get HEIF image");

        return new HeifHandle(handle, HandleKind.ImageHandle);
    }

    private HeifHandle? FindPictureTrack(out uint id)
    {
        id = 0;
        int count = NativeMethods.heif_context_number_of_sequence_tracks(Context);
        if (count == 0)
        {
            return null;
        }

        // libheif writes every ID. The array must match the full track count, even for MaxFrames = 1.
        uint[] ids = new uint[count];
        NativeMethods.heif_context_get_track_ids(Context, ids);
        foreach (uint candidate in ids)
        {
            HeifHandle handle = new(NativeMethods.heif_context_get_track(Context, candidate), HandleKind.Track);
            if (NativeMethods.heif_track_get_track_handler_type(handle) == NativeMethods.PictureTrack)
            {
                id = candidate;
                return handle;
            }

            handle.Dispose();
        }

        return null;
    }

    private FrameDescriptor[] ReadItems(int requested, HeifDecoderOptions limits, CancellationToken cancellationToken)
    {
        NativeMethods.heif_context_get_primary_image_ID(Context, out uint primary).ThrowIfError("Get primary image");
        PrimaryItemId = primary;
        int available = NativeMethods.heif_context_get_number_of_top_level_images(Context);
        SourceFrameCount = available;
        int count = limits.ItemId.HasValue ? 1 : Math.Min(requested, available);
        if (count <= 0 || count > limits.MaxFrameCount)
        {
            throw new InvalidImageContentException("Invalid HEIF image count or collection exceeds MaxFrameCount.");
        }

        uint[] ids = new uint[count];
        if (limits.ItemId is uint selected)
        {
            if (NativeMethods.heif_context_is_top_level_image_ID(Context, selected) == 0)
            {
                throw new InvalidImageContentException($"No top-level image with ID {selected}.");
            }

            ids[0] = selected;
        }
        else
        {
            if (count > 1 && NativeMethods.heif_context_get_list_of_top_level_image_IDs(Context, ids, count) != count)
            {
                throw new InvalidImageContentException("Incomplete HEIF item list.");
            }

            PutPrimaryFirst(ids, primary);
        }

        int remaining = RemainingMetadataBytes;
        FrameDescriptor[] frames = new FrameDescriptor[count];
        for (int index = 0; index < count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using HeifHandle handle = OpenItem(ids[index]);
            int width = NativeMethods.heif_image_handle_get_width(handle);
            int height = NativeMethods.heif_image_handle_get_height(handle);
            ValidateDimensions(width, height, limits.MaxPixels / count);

            // libheif applies container transforms. EXIF is a fallback for older camera files only.
            bool oriented = HasProperty(ids[index], NativeMethods.Rotation) || HasProperty(ids[index], NativeMethods.Mirror);
            bool useExif = limits.UseExifOrientation && !oriented;
            bool skip = limits.GeneralOptions.SkipMetadata;
            ExifProfile? exif = !skip || useExif ? HeifMetadataReader.ReadExif(handle, ref remaining) : null;
            ushort orientation = 1;
            if (useExif && exif is not null && exif.TryGetValue(ExifTag.Orientation, out var tag) && tag.Value is >= 2 and <= 8)
            {
                orientation = tag.Value;
            }

            exif?.RemoveValue(ExifTag.Orientation);
            Size size = orientation >= 5 ? new Size(height, width) : new Size(width, height);
            frames[index] = new FrameDescriptor(ids[index], size, TimeSpan.Zero)
            {
                Orientation = orientation,
                HasContainerOrientation = oriented,
                Exif = !skip && exif?.Values.Count > 0 ? exif : null
            };
        }

        RemainingMetadataBytes = remaining;
        return frames;
    }

    private bool HasProperty(uint id, uint type)
        => NativeMethods.heif_item_get_properties_of_type(Context, id, type, IntPtr.Zero, 0) > 0;

    internal static void PutPrimaryFirst(Span<uint> ids, uint primary)
    {
        // The primary may be outside the prefix returned for MaxFrames.
        int index = ids.IndexOf(primary);
        int move = index < 0 ? ids.Length - 1 : index;
        ids[..move].CopyTo(ids[1..]);
        ids[0] = primary;
    }

    internal static ReadOnlyMemory<byte> Read(Stream stream, int maximum, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        const int chunk = 81920;
        long remaining = stream.CanSeek ? Math.Max(0, stream.Length - stream.Position) : Math.Min(chunk, maximum);
        if (remaining > maximum)
        {
            throw new InvalidImageContentException("HEIF input exceeds MaxInputBytes.");
        }

        byte[] buffer = new byte[(int)remaining];
        int length = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (length == buffer.Length)
            {
                // Check EOF before growing or rejecting an input exactly at the limit.
                int next = stream.ReadByte();
                if (next < 0)
                {
                    break;
                }

                if (length == maximum)
                {
                    throw new InvalidImageContentException("HEIF input exceeds MaxInputBytes.");
                }

                Array.Resize(ref buffer, (int)Math.Min(maximum, Math.Max(chunk, 2L * length)));
                buffer[length++] = (byte)next;
                continue;
            }

            int count = stream.Read(buffer, length, Math.Min(chunk, buffer.Length - length));
            if (count == 0)
            {
                break;
            }

            length += count;
        }

        return buffer.AsMemory(0, length);
    }

    internal static void ValidateDimensions(int width, int height, long maximum)
    {
        if (width <= 0 || height <= 0 || (long)width * height > maximum || width > int.MaxValue / 4)
        {
            throw new InvalidImageContentException("HEIF dimensions are invalid or exceed MaxPixels.");
        }
    }
}
