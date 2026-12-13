namespace ImageSharp.Heif.Tests;

// Paths are relative to Heif.TestData.Sources. A sample can serve several scenarios.
internal static class HeifFiles
{
    private const string Core = "heic.fyi/Samples/Core/";
    private const string Detection = "heic.fyi/Samples/Detection/";
    private const string Negative = "heic.fyi/Samples/Negative/";

    internal const string ItemLimit = "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/Limits/item-count-1026.heic";
    internal const string ExifOnlyRotation = "Mendeley-Data/Samples/iPhone-8-Plus-16.7.11.heic";
    internal const string Portrait = "Zenodo/Prosser-17114909/Samples/iPhone-16-18.2.1.heic";
    internal const string OddCrop = "heic.best/Samples/crop-odd-height.heic";
    internal const string Alpha = Core + "alpha-transparency.heic";
    internal const string Srgb = Core + "basic-8bit-srgb.heic";
    internal const string CameraHif = Core + "camera-style-10bit-422.hif";
    internal const string Depth = Core + "depth-map.heic";
    internal const string DisplayP3 = Core + "display-p3-10bit.heic";
    internal const string ExifGps = Core + "exif-gps-date.heic";
    internal const string GenericHeif = Core + "generic-mif1-brand.heif";
    internal const string HdrPq = Core + "hdr-pq-10bit-bt2020.heic";
    internal const string Burst = Core + "multi-image-burst.heic";
    internal const string Thumbnail = Core + "thumbnail-embedded.heic";
    internal const string WrongExtension = Detection + "heic-with-jpg-extension.jpg";
    internal const string Sequence = Detection + "image-sequence.heics";
    internal const string Truncated = Negative + "broken-truncated.heic";

    internal static readonly string[] IPhones =
    [
        "Harvard-Dataverse/AeEggCounter-Testing-TL5NP2/Samples/iPhone-16-Pro-Max-18.5.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-12-Pro-Max-16.0.2-alpha.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-12-Pro-Max-16.0.2.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-15-Pro-Max-17.0.3.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-15-Pro-Max-17.1.1.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-15-Pro-Max-17.2.1.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-15-Pro-Max-17.4.1.heic",
        "Harvard-Dataverse/AeEggCounter-Training-9CWR4C/Samples/iPhone-15-Pro-Max-17.5.heic",
        "Harvard-Dataverse/Biochar-U5YLH5/Samples/iPhone-14-Pro-16.5.heic",
        "Harvard-Dataverse/BrxC-Gels-SMUULI/Samples/iPhone-XR-16.2.heic",
        "Harvard-Dataverse/Grain-Properties-31KT36/Samples/iPhone-X-15.2.1.heic",
        "Harvard-Dataverse/Sugarcane-CSJQLR/Samples/iPhone-11-14.6.heic",
        "Mendeley-Data/Samples/iPhone-7-Plus-15.7.9.heic",
        ExifOnlyRotation,
        "Zenodo/BioImage-16993297/Samples/iPhone-12-16.6.1.heic",
        "Zenodo/Bivalves-17195716/Samples/iPhone-11-Pro-18.5.heic",
        "Zenodo/Butterfly-14227327/Samples/iPhone-14-Pro-17.5.1.heic",
        "Zenodo/Carbonate-14541699/Samples/iPhone-11-16.6.1.heic",
        "Zenodo/Contagion-7730459/Samples/iPhone-11-14.0.1.heic",
        "Zenodo/DATS-4323494/Samples/iPhone-12-Pro-14.3.heic",
        "Zenodo/Diatoms-22284596/Samples/iPhone-12-17.6.1.heic",
        "Zenodo/Eclipse-11075267/Samples/iPhone-SE-3rd-generation-17.2.1.heic",
        "Zenodo/Elastomers-19217336/Samples/iPhone-12-mini-17.5.1.heic",
        "Zenodo/Elderly-Vision-21402392/Samples/iPhone-13-Pro-15.0.heic",
        "Zenodo/Elderly-Vision-21402392/Samples/iPhone-13-Pro-15.5.heic",
        "Zenodo/Fieldnotes-17765342/Samples/iPhone-13-Pro-Max-17.2.1.heic",
        "Zenodo/Forest-23219291/Samples/iPhone-15-18.6.2.heic",
        "Zenodo/Golf-5519493/Samples/iPhone-7-Plus-12.4.1.heic",
        "Zenodo/Governance-23288215/Samples/iPhone-17-Pro-Max-26.5.1.heic",
        "Zenodo/Ikat-12050594/Samples/iPhone-12-mini-17.2.1.heic",
        "Zenodo/Interior-16595027/Samples/iPhone-14-Pro-Max-18.1.1.heic",
        "Zenodo/Interior-16595027/Samples/iPhone-14-Pro-Max-18.2.1.heic",
        "Zenodo/Jupiter-15191509/Samples/iPhone-14-Pro-Max-18.2.heic",
        "Zenodo/Kale-24722544/Samples/iPhone-17-Pro-Max-26.6.1.heic",
        "Zenodo/Kale-24722544/Samples/iPhone-17-Pro-Max-26.7.2.heic",
        "Zenodo/Laser-Synthesis-21340299/Samples/iPhone-11-16.0.heic",
        "Zenodo/Laser-Synthesis-21340299/Samples/iPhone-11-17.0.heic",
        "Zenodo/Macrocheles-13312836/Samples/iPhone-13-Pro-Max-17.3.1.heic",
        "Zenodo/Mens-Health-17727958/Samples/iPhone-13-18.6.2.heic",
        "Zenodo/NHMA-10731089/Samples/iPhone-8-Plus-16.7.heic",
        "Zenodo/Northern-Virginia-24352528/Samples/iPhone-18-Pro-Max-27.0.1.heic",
        "Zenodo/Particles-21940871/Samples/iPhone-12-Pro-17.5.1.heic",
        Portrait,
        "Zenodo/Pumice-17129401/Samples/iPhone-12-Pro-14.8.heic",
        "Zenodo/Resonance-22046636/Samples/iPhone-Air-26.5.heic",
        "Zenodo/Siafi-24745505/Samples/iPhone-16e-27.2.1.heic",
        "Zenodo/Silk-24133372/Samples/iPhone-14-26.6.heic",
        "Zenodo/Skopou-20793576/Samples/iPhone-14-26.1.heic",
        "Zenodo/Stem-Cell-15834887/Samples/iPhone-SE-2nd-generation-14.4.heic"
    ];

    internal static readonly string[] IPads =
    [
        "Zenodo/Eclipse-11075267/Samples/iPad-mini-5th-generation-17.3.1.heic",
        "Zenodo/Microfluidics-20145756/Samples/iPad-Pro-13-inch-M5-26.3.1.heic"
    ];

    internal static readonly string[] Samsung =
    [
        "Zenodo/FRB-18518548/Samples/Galaxy-S24-Ultra.heic",
        "Zenodo/Farmers-Shield-12191078/Samples/SM-E236B.heic",
        "Zenodo/Leishmaniasis-22234772/Samples/SM-A536E.heic",
        "Zenodo/Ricehusk-19590418/Samples/SM-A127F.heic",
        "Zenodo/Temple-19468980/Samples/Galaxy-A16-5G.heic"
    ];

    internal static readonly string[] Cameras =
    [
        OddCrop
    ];

    internal static readonly string[] PixelFormats =
    [
        Srgb,
        CameraHif,
        Core + "chroma-420.heic",
        Core + "chroma-444.heic",
        Core + "greyscale-monochrome.heic",
        DisplayP3,
        HdrPq,
        "Zenodo/Oviedo-19495918/Samples/HEVC-10bit-420.heic",
        "Zenodo/Oviedo-19495918/Samples/HEVC-10bit-444.heic"
    ];

    internal static readonly string[] Grids =
    [
        Core + "grid-12mp-512px-tiles.heic",
        "heic.fyi/Samples/Large/large-48mp-grid.heic"
    ];

    internal static readonly string[] Orientations =
    [
        Core + "orientation-1.heic",
        Core + "orientation-2.heic",
        Core + "orientation-3.heic",
        Core + "orientation-4.heic",
        Core + "orientation-5.heic",
        Core + "orientation-6.heic",
        Core + "orientation-7.heic",
        Core + "orientation-8.heic"
    ];

    internal static readonly string[] Unsupported =
    [
        Negative + "av1-image.avif",
        Negative + "broken-ftyp.heic",
        Negative + "jpeg-with-heic-extension.heic"
    ];

    internal static readonly string[] DetectionCases = [GenericHeif, WrongExtension, CameraHif, Srgb, Sequence];

    internal static IEnumerable<string> All =>
    [
        .. IPhones, .. IPads, .. Samsung, .. Cameras, .. PixelFormats, .. Grids, .. Orientations,
        .. Unsupported, Alpha, Depth, ExifGps, GenericHeif, Burst, Thumbnail, WrongExtension, Sequence,
        ItemLimit, Truncated
    ];
}
