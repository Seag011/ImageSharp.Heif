using System.Runtime.InteropServices;
using ImageSharp.Heif.Interop;

namespace ImageSharp.Heif;

/// <summary>Native version and HEVC capability diagnostics.</summary>
public static class HeifRuntime
{
    internal const string MinimumVersion = "1.23.7";
    private static readonly string[] LibraryNames = OperatingSystem.IsWindows()
        ? ["libheif.dll", "heif.dll"]
        : ["libheif.so.1", "libheif.so"];

    private static readonly Lazy<(IntPtr Handle, string Name)> Library = new(LoadLibrary);
    private static readonly Lazy<string> Initialization = new(Initialize);

    /// <summary>The absolute path of the loaded libheif library.</summary>
    public static string LibraryName => Library.Value.Name;

    /// <summary>Version reported by the loaded native libheif library.</summary>
    public static string Version => Initialization.Value;

    /// <summary>Whether the loaded library has an HEVC decoder.</summary>
    public static bool CanDecode => EnsureInitialized() && NativeMethods.heif_have_decoder_for_format(NativeMethods.Hevc) != 0;

    /// <summary>Whether the loaded library has an HEVC encoder.</summary>
    public static bool CanEncode => EnsureInitialized() && NativeMethods.heif_have_encoder_for_format(NativeMethods.Hevc) != 0;

    static HeifRuntime()
    {
        NativeLibrary.SetDllImportResolver(
            typeof(HeifRuntime).Assembly,
            (name, _, _) => name == NativeMethods.Library ? Library.Value.Handle : IntPtr.Zero);
    }

    internal static bool EnsureInitialized()
    {
        _ = Version;
        return true;
    }

    private static void EnsureSupportedPlatform()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 || (!OperatingSystem.IsWindows() && !OperatingSystem.IsLinux()))
        {
            throw new PlatformNotSupportedException("ImageSharp.Heif supports Windows x64 and Linux x64.");
        }
    }

    internal static string RequireLibraryFile(string directory)
    {
        EnsureSupportedPlatform();

        string fullPath = Path.GetFullPath(directory);

        return LibraryNames
            .Select(name => Path.Combine(fullPath, name))
            .FirstOrDefault(File.Exists)
            ?? throw new DllNotFoundException(
                $"Expected {string.Join(" or ", LibraryNames)} in '{fullPath}'. " +
                "Set HeifNativeDirectory or HeifAutoInstall=true in the referencing project or application, or set HEIF_LIBRARY_PATH to an absolute file path.");
    }

    private static (IntPtr, string) LoadLibrary()
    {
        string? path = Environment.GetEnvironmentVariable("HEIF_LIBRARY_PATH");
        if (string.IsNullOrEmpty(path))
        {
            string directory = Path.Combine(AppContext.BaseDirectory, "heif", OperatingSystem.IsWindows() ? "win-x64" : "linux-x64");
            return LoadFile(RequireLibraryFile(directory));
        }

        EnsureSupportedPlatform();
        if (!Path.IsPathFullyQualified(path))
        {
            throw new DllNotFoundException("HEIF_LIBRARY_PATH must be an absolute path to the native libheif file.");
        }

        return LoadFile(path);
    }

    private static (IntPtr, string) LoadFile(string path)
    {
        try
        {
            const DllImportSearchPath flags = DllImportSearchPath.UseDllDirectoryForDependencies | DllImportSearchPath.SafeDirectories;
            return (NativeLibrary.Load(path, typeof(HeifRuntime).Assembly, flags), path);
        }
        catch (DllNotFoundException exception)
        {
            throw new DllNotFoundException($"Cannot load '{path}' or its dependencies. Check HEIF_LIBRARY_PATH and run 'heif doctor'.", exception);
        }
    }

    private static string Initialize()
    {
        uint version = NativeMethods.heif_get_version_number();
        string text = Marshal.PtrToStringUTF8(NativeMethods.heif_get_version()) ?? "unknown";
        if (version < 0x01170700)
        {
            throw new NotSupportedException($"Found libheif {text} ({LibraryName}). Version {MinimumVersion}+ is required. Run 'heif update' or set HEIF_LIBRARY_PATH.");
        }

        // Process lifetime initialization. Other callers may share the same library.
        NativeMethods.heif_init(IntPtr.Zero).ThrowIfError("Initialize libheif");
        return text;
    }
}
