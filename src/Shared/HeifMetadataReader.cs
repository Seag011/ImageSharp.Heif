using System.Buffers.Binary;
using System.Runtime.InteropServices;
using ImageSharp.Heif.Interop;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Metadata;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.Metadata.Profiles.Icc;
using SixLabors.ImageSharp.Metadata.Profiles.Xmp;

namespace ImageSharp.Heif;

internal static class HeifMetadataReader
{
    public static void ReadProperties(HeifHandle item, HeifFrameMetadata metadata)
    {
        int luma = NativeMethods.heif_image_handle_get_luma_bits_per_pixel(item);
        int chroma = NativeMethods.heif_image_handle_get_chroma_bits_per_pixel(item);
        metadata.BitDepth = luma > 0 ? luma : null;
        metadata.ChromaBitDepth = chroma > 0 ? chroma : null;
        metadata.HasAlpha = NativeMethods.heif_image_handle_has_alpha_channel(item) != 0;
        metadata.ThumbnailCount = NativeMethods.heif_image_handle_get_number_of_thumbnails(item);
        metadata.DepthImageCount = NativeMethods.heif_image_handle_get_number_of_depth_images(item);
        const int omitAlphaAndDepth = 2 | 4;
        metadata.AuxiliaryImageCount = NativeMethods.heif_image_handle_get_number_of_auxiliary_images(item, omitAlphaAndDepth);
        if (NativeMethods.heif_image_handle_get_preferred_decoding_colorspace(item, out int space, out int layout).Code == 0)
        {
            metadata.ChromaSubsampling = (space, layout) switch
            {
                (2, _) => HeifChromaSubsampling.Monochrome,
                (0, 1) => HeifChromaSubsampling.Yuv420,
                (0, 2) => HeifChromaSubsampling.Yuv422,
                (0, 3) => HeifChromaSubsampling.Yuv444,
                _ => HeifChromaSubsampling.Unknown
            };
        }
    }

    public static ExifProfile? ReadExif(HeifHandle handle, ref int remaining)
    {
        byte[]? block = ReadBlock(handle, "Exif", ref remaining);

        return block is null ? null : new ExifProfile(ExtractExif(block));
    }

    public static void Populate(
        ImageMetadata metadata,
        ImageFrameMetadata frame,
        HeifHandle handle,
        bool primary,
        ref int remaining)
    {
        int profileLength = Consume(NativeMethods.heif_image_handle_get_raw_color_profile_size(handle).ToUInt64(), ref remaining);
        if (profileLength != 0)
        {
            byte[] profile = new byte[profileLength];
            NativeMethods.heif_image_handle_get_raw_color_profile(handle, profile).ThrowIfError("Read ICC");
            frame.IccProfile = new IccProfile(profile);
        }

        byte[]? xmp = ReadBlock(handle, "mime", ref remaining, "application/rdf+xml");
        if (xmp is not null)
        {
            frame.XmpProfile = new XmpProfile(xmp);
        }

        if (primary)
        {
            metadata.IccProfile = frame.IccProfile?.DeepClone();
            metadata.ExifProfile = frame.ExifProfile?.DeepClone();
            metadata.XmpProfile = frame.XmpProfile?.DeepClone();
        }
    }

    internal static byte[] ExtractExif(ReadOnlySpan<byte> data)
    {
        if (data.Length < 4)
        {
            throw new InvalidImageContentException("HEIF EXIF block has no TIFF offset.");
        }

        uint offset = BinaryPrimitives.ReadUInt32BigEndian(data);
        if (offset > (uint)(data.Length - 4) || data.Length - 4 - offset < 8)
        {
            throw new InvalidImageContentException("HEIF EXIF TIFF offset is outside the metadata block.");
        }

        return data.Slice(checked((int)offset + 4)).ToArray();
    }

    private static byte[]? ReadBlock(HeifHandle handle, string type, ref int remaining, string? contentType = null)
    {
        uint[] ids = new uint[64];
        int count = NativeMethods.heif_image_handle_get_list_of_metadata_block_IDs(handle, type, ids, ids.Length);
        for (int i = 0; i < count; i++)
        {
            if (contentType is not null && Marshal.PtrToStringUTF8(NativeMethods.heif_image_handle_get_metadata_content_type(handle, ids[i])) != contentType)
            {
                continue;
            }

            int length = Consume(NativeMethods.heif_image_handle_get_metadata_size(handle, ids[i]).ToUInt64(), ref remaining);
            if (length == 0)
            {
                continue;
            }

            byte[] data = new byte[length];
            NativeMethods.heif_image_handle_get_metadata(handle, ids[i], data).ThrowIfError("Read HEIF metadata");

            return data;
        }

        return null;
    }

    private static int Consume(ulong length, ref int remaining)
    {
        if (length > (ulong)remaining)
        {
            throw new InvalidImageContentException("HEIF metadata exceeds MaxMetadataBytes.");
        }

        remaining -= (int)length;
        return (int)length;
    }
}
