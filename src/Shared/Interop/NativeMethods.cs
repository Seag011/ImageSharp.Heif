using System.Runtime.InteropServices;

namespace ImageSharp.Heif.Interop;

internal static class NativeMethods
{
    internal const string Library = "heif";
    internal const int Hevc = 1;
    internal const uint PictureTrack = 0x70696374; // pict
    internal const uint Rotation = 0x69726F74; // irot
    internal const uint Mirror = 0x696D6972; // imir
    internal const int Rgb = 1;
    internal const int Rgba = 11;
    internal const int Interleaved = 10;

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_get_version();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint heif_get_version_number();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_init(IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_have_decoder_for_format(int format);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_have_encoder_for_format(int format);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_context_alloc();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_context_free(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_context_get_security_limits(HeifHandle context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_read_from_memory_without_copy(HeifHandle context, IntPtr data, UIntPtr length, IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_get_primary_image_ID(HeifHandle context, out uint id);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_context_get_number_of_top_level_images(HeifHandle context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_context_get_list_of_top_level_image_IDs(HeifHandle context, [Out] uint[] ids, int count);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_get_image_handle(HeifHandle context, uint id, out IntPtr handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_context_is_top_level_image_ID(HeifHandle context, uint id);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_item_get_properties_of_type(HeifHandle context, uint id, uint type, IntPtr list, int count);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_luma_bits_per_pixel(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_chroma_bits_per_pixel(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_has_alpha_channel(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_number_of_thumbnails(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_number_of_depth_images(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_number_of_auxiliary_images(HeifHandle handle, int filter);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_image_handle_get_preferred_decoding_colorspace(HeifHandle handle, out int colorSpace, out int chroma);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_track_has_alpha_channel(HeifHandle track);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_set_primary_image(HeifHandle context, HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_track_options_alloc();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_track_options_release(IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_track_options_set_timescale(HeifHandle options, uint timescale);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_context_set_number_of_sequence_repetitions(HeifHandle context, uint repetitions);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_sequence_encoding_options_alloc();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_sequence_encoding_options_release(IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_add_visual_sequence_track(
        HeifHandle context,
        ushort width,
        ushort height,
        uint trackType,
        HeifHandle trackOptions,
        HeifHandle sequenceOptions,
        out IntPtr track);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_image_set_duration(HeifHandle image, uint duration);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_track_encode_sequence_image(HeifHandle track, HeifHandle image, HeifHandle encoder, HeifHandle options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_track_encode_end_of_sequence(HeifHandle track, HeifHandle encoder);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_context_number_of_sequence_tracks(HeifHandle context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_context_get_track_ids(HeifHandle context, [Out] uint[] ids);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_context_get_track(HeifHandle context, uint id);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_track_release(IntPtr track);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint heif_track_get_track_handler_type(HeifHandle track);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint heif_track_get_timescale(HeifHandle track);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint heif_track_get_number_of_repetitions(HeifHandle track);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_track_get_image_resolution(HeifHandle track, out ushort width, out ushort height);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_track_decode_next_image(HeifHandle track, out IntPtr image, int colorspace, int chroma, IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern uint heif_image_get_duration(HeifHandle image);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_image_handle_release(IntPtr handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_width(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_height(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_decode_image(HeifHandle handle, out IntPtr image, int colorspace, int chroma, IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_image_release(IntPtr image);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_get_width(HeifHandle image, int channel);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_get_height(HeifHandle image, int channel);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_image_get_plane_readonly(HeifHandle image, int channel, out int stride);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_image_get_plane(HeifHandle image, int channel, out int stride);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_image_create(int width, int height, int colorspace, int chroma, out IntPtr image);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_image_add_plane(HeifHandle image, int channel, int width, int height, int bitDepth);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_get_encoder_for_format(HeifHandle context, int format, out IntPtr encoder);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_encoder_release(IntPtr encoder);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_encoder_set_lossy_quality(HeifHandle encoder, int quality);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_encoding_options_alloc();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void heif_encoding_options_free(IntPtr options);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_encode_image(HeifHandle context, HeifHandle image, HeifHandle encoder, HeifHandle options, out IntPtr handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_write(HeifHandle context, ref HeifWriter writer, IntPtr userData);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern UIntPtr heif_image_handle_get_raw_color_profile_size(HeifHandle handle);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_image_handle_get_raw_color_profile(HeifHandle handle, byte[] data);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_image_set_raw_color_profile(HeifHandle image, [MarshalAs(UnmanagedType.LPUTF8Str)] string type, byte[] data, UIntPtr length);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int heif_image_handle_get_list_of_metadata_block_IDs(HeifHandle handle, [MarshalAs(UnmanagedType.LPUTF8Str)] string? type, [Out] uint[] ids, int count);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr heif_image_handle_get_metadata_content_type(HeifHandle handle, uint id);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern UIntPtr heif_image_handle_get_metadata_size(HeifHandle handle, uint id);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_image_handle_get_metadata(HeifHandle handle, uint id, byte[] data);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_add_exif_metadata(HeifHandle context, HeifHandle handle, byte[] data, int length);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern HeifError heif_context_add_XMP_metadata(HeifHandle context, HeifHandle handle, byte[] data, int length);
}
