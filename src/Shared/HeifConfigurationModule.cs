using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

namespace ImageSharp.Heif;

/// <summary>Registers HEIF detection, decoding and encoding in an ImageSharp configuration.</summary>
public sealed class HeifConfigurationModule : IImageFormatConfigurationModule
{
    private readonly HeifDecoder decoder;
    private readonly HeifEncoder encoder;

    /// <summary>Creates a registration module. Unspecified codecs use their default settings.</summary>
    public HeifConfigurationModule(HeifDecoder? decoder = null, HeifEncoder? encoder = null)
    {
        this.decoder = decoder ?? new HeifDecoder();
        this.encoder = encoder ?? new HeifEncoder();
    }

    /// <summary>Registers the detector, encoder and decoder in this ImageSharp configuration.</summary>
    public void Configure(Configuration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        configuration.ImageFormatsManager.SetDecoder(HeifFormat.Instance, decoder);
        configuration.ImageFormatsManager.SetEncoder(HeifFormat.Instance, encoder);
        configuration.ImageFormatsManager.AddImageFormatDetector(new HeifImageFormatDetector());
    }
}
