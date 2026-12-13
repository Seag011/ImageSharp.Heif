using System.Runtime.InteropServices;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageSharp.Heif.Interop;

internal static class HeifPixels
{
    internal static unsafe HeifHandle Create<TPixel>(
        Configuration configuration,
        ImageFrame<TPixel> frame,
        Size size,
        bool checkTransparency,
        out bool hasTransparency,
        CancellationToken cancellationToken)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        NativeMethods.heif_image_create(size.Width, size.Height, NativeMethods.Rgb, NativeMethods.Rgba, out IntPtr pointer).ThrowIfError("Create HEIF image");
        HeifHandle native = new(pointer, HandleKind.Image);
        try
        {
            NativeMethods.heif_image_add_plane(native, NativeMethods.Interleaved, size.Width, size.Height, 8).ThrowIfError("Allocate RGBA plane");
            IntPtr plane = NativeMethods.heif_image_get_plane(native, NativeMethods.Interleaved, out int stride);
            if (plane == IntPtr.Zero || stride < checked(size.Width * 4))
            {
                throw new InvalidOperationException("libheif returned an invalid RGBA plane.");
            }

            bool transparent = false;
            frame.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < size.Height; y++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Span<Rgba32> row = new((byte*)plane + (long)y * stride, size.Width);
                    PixelOperations<TPixel>.Instance.ToRgba32(configuration, accessor.GetRowSpan(y)[..size.Width], row);
                    if (checkTransparency && !transparent)
                    {
                        transparent = ContainsTransparency(row);
                    }
                }
            });
            hasTransparency = transparent;

            return native;
        }
        catch
        {
            native.Dispose();
            throw;
        }
    }

    // libheif decides whether to create the alpha track when it sees the very first frame.
    internal static bool HasTransparency<TPixel>(Image<TPixel> image, CancellationToken cancellationToken)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (image.PixelType.AlphaRepresentation == PixelAlphaRepresentation.None)
        {
            return false;
        }

        Configuration configuration = image.ImageConfiguration();
        using var buffer = typeof(TPixel) == typeof(Rgba32)
            ? null
            : configuration.MemoryAllocator.Allocate<Rgba32>(image.Width);
        foreach (ImageFrame<TPixel> frame in image.Frames)
        {
            bool transparent = false;
            frame.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < image.Height && !transparent; y++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Span<TPixel> pixels = accessor.GetRowSpan(y);
                    if (typeof(TPixel) == typeof(Rgba32))
                    {
                        transparent = ContainsTransparency(MemoryMarshal.Cast<TPixel, Rgba32>(pixels));
                    }
                    else
                    {
                        Span<Rgba32> row = buffer!.Memory.Span[..image.Width];
                        PixelOperations<TPixel>.Instance.ToRgba32(configuration, pixels, row);
                        transparent = ContainsTransparency(row);
                    }
                }
            });

            if (transparent)
            {
                return true;
            }
        }

        return false;
    }

    internal static bool HasEmptyPadding<TPixel>(ImageFrame<TPixel> frame, Size size, CancellationToken cancellationToken)
        where TPixel : unmanaged, IPixel<TPixel>
    {
        if (size.Width <= 0 || size.Height <= 0 || size.Width > frame.Width || size.Height > frame.Height)
        {
            return false;
        }

        bool empty = true;
        frame.ProcessPixelRows(accessor =>
        {
            for (int y = 0; y < frame.Height; y++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int start = y < size.Height ? size.Width : 0;
                foreach (TPixel pixel in accessor.GetRowSpan(y)[start..])
                {
                    if (!pixel.Equals(default(TPixel)))
                    {
                        empty = false;
                        return;
                    }
                }
            }
        });

        return empty;
    }

    private static bool ContainsTransparency(ReadOnlySpan<Rgba32> row)
    {
        foreach (Rgba32 pixel in row)
        {
            if (pixel.A != byte.MaxValue)
            {
                return true;
            }
        }

        return false;
    }
}
