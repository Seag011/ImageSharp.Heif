using System.Runtime.InteropServices;

namespace ImageSharp.Heif.Interop;

[StructLayout(LayoutKind.Sequential)]
internal readonly struct HeifError
{
    public readonly int Code;
    public readonly int Subcode;
    public readonly IntPtr Message;

    public HeifError(int code, int subcode)
    {
        Code = code;
        Subcode = subcode;
        Message = IntPtr.Zero;
    }

    public void ThrowIfError(string operation)
    {
        if (Code != 0)
        {
            throw new HeifCodecException(operation, Code, Subcode, Marshal.PtrToStringUTF8(Message) ?? "Native operation failed");
        }
    }
}

[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
internal delegate HeifError WriteCallback(IntPtr context, IntPtr data, UIntPtr size, IntPtr userData);

[StructLayout(LayoutKind.Sequential)]
internal struct HeifWriter
{
    public int Version;
    public WriteCallback Write;
}

// The first two fields of heif_encoding_options. libheif allocates and initializes the full struct.
[StructLayout(LayoutKind.Sequential)]
internal struct EncodingOptionsPrefix
{
    public byte Version;
    public byte SaveAlphaChannel;
}

// Prefix through v2 of heif_sequence_encoding_options. The embedded color options
// occupy 16 bytes including native enum alignment. The library owns later fields.
[StructLayout(LayoutKind.Sequential)]
internal struct SequenceOptionsPrefix
{
    public byte Version;
    public IntPtr OutputNclxProfile;
    public byte ConversionVersion;
    public int Downsampling;
    public int Upsampling;
    public byte OnlyPreferred;
    public int GopStructure;
    public int KeyframeDistanceMin;
    public int KeyframeDistanceMax;
    public int SaveAlphaChannel;
}

// Prefix of heif_security_limits, through version 2. Later fields remain untouched.
[StructLayout(LayoutKind.Sequential)]
internal struct SecurityLimits
{
    public byte Version;
    public ulong MaxImageSizePixels;
    public ulong MaxNumberOfTiles;
    public uint MaxBayerPatternPixels;
    public uint MaxItems;
    public uint MaxColorProfileSize;
    public ulong MaxMemoryBlockSize;
    public uint MaxComponents;
    public uint MaxIlocExtentsPerItem;
    public uint MaxSizeEntityGroup;
    public uint MaxChildrenPerBox;
    public ulong MaxTotalMemory;
}

internal enum HandleKind
{
    Context,
    Image,
    ImageHandle,
    Track,
    Encoder,
    EncodingOptions,
    TrackOptions,
    SequenceOptions
}

internal sealed class HeifHandle : SafeHandle
{
    private readonly HandleKind kind;
    public override bool IsInvalid => handle == IntPtr.Zero;

    public HeifHandle(IntPtr value, HandleKind kind) : base(IntPtr.Zero, true)
    {
        if (value == IntPtr.Zero)
        {
            throw new OutOfMemoryException("libheif returned a null handle.");
        }

        this.kind = kind;
        SetHandle(value);
    }

    protected override bool ReleaseHandle()
    {
        switch (kind)
        {
            case HandleKind.Context:
                NativeMethods.heif_context_free(handle);
                break;
            case HandleKind.Image:
                NativeMethods.heif_image_release(handle);
                break;
            case HandleKind.ImageHandle:
                NativeMethods.heif_image_handle_release(handle);
                break;
            case HandleKind.Track:
                NativeMethods.heif_track_release(handle);
                break;
            case HandleKind.Encoder:
                NativeMethods.heif_encoder_release(handle);
                break;
            case HandleKind.TrackOptions:
                NativeMethods.heif_track_options_release(handle);
                break;
            case HandleKind.SequenceOptions:
                NativeMethods.heif_sequence_encoding_options_release(handle);
                break;
            case HandleKind.EncodingOptions:
                NativeMethods.heif_encoding_options_free(handle);
                break;
        }

        return true;
    }
}
