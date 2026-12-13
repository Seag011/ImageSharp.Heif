using System.Reflection;
using System.Runtime.InteropServices;
using ImageSharp.Heif.Interop;

namespace ImageSharp.Heif.Tools;

internal static class Program
{
    private const string Usage = """
        heif doctor [--path DIRECTORY]
        heif version
        heif install|update [--path DIRECTORY] [--rid win-x64|linux-x64] [--archive FILE_OR_DIRECTORY] [--offline] [--dry-run]

        install prepares verified local files, including GPL x265, and stops on a conflict.
        update replaces mismatched files. Both default to ./heif/<rid>.
        doctor checks --path, HEIF_LIBRARY_PATH or ./heif/<rid>, in that order.
        """;

    public static int Main(string[] args)
    {
        try
        {
            if (args is [] or ["--help"] or ["-h"])
            {
                Console.WriteLine(Usage);
                return 0;
            }

            if (args is ["version"] or ["--version"])
            {
                string? version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
                Console.WriteLine($"Seag011.ImageSharp.Heif.Tools {version} (requires libheif {HeifRuntime.MinimumVersion}+)");
                return 0;
            }

            if (args is ["prepare-build"])
            {
                string rid = Environment.GetEnvironmentVariable("HEIF_BUILD_RID") ?? throw new ArgumentException("Missing HEIF_BUILD_RID.");
                string path = Environment.GetEnvironmentVariable("HEIF_BUILD_CACHE") ?? throw new ArgumentException("Missing HEIF_BUILD_CACHE.");
                LocalRuntime.Prepare(
                    rid,
                    path,
                    Environment.GetEnvironmentVariable("HEIF_BUILD_ARCHIVE"),
                    string.Equals(Environment.GetEnvironmentVariable("HEIF_BUILD_OFFLINE"), "true", StringComparison.OrdinalIgnoreCase),
                    operation: RuntimeOperation.BuildCache);

                return 0;
            }

            if (args is ["doctor", "--path", var folder])
            {
                return Doctor(folder);
            }

            if (args is ["doctor"])
            {
                return Doctor();
            }

            if (args[0] is not ("install" or "update"))
            {
                throw new ArgumentException(Usage);
            }

            return InstallLocal(args);
        }
        catch (ArgumentException error)
        {
            Console.Error.WriteLine(error.Message);
            return 2;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidOperationException or NotSupportedException or BadImageFormatException or DllNotFoundException
            or EntryPointNotFoundException or HeifCodecException or HttpRequestException or TaskCanceledException or InvalidDataException)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }

    private static int InstallLocal(string[] args)
    {
        string rid = RuntimeInformation.RuntimeIdentifier;
        string? path = null;
        string? archive = null;
        bool dryRun = false;
        bool offline = false;
        for (int i = 1; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--rid" when i + 1 < args.Length:
                    rid = args[++i];
                    break;
                case "--path" when i + 1 < args.Length:
                    path = args[++i];
                    break;
                case "--archive" when i + 1 < args.Length:
                    archive = args[++i];
                    break;
                case "--offline":
                    offline = true;
                    break;
                case "--dry-run":
                    dryRun = true;
                    break;
                default:
                    throw new ArgumentException(Usage);
            }
        }

        path ??= DefaultDirectory(rid);
        RuntimeOperation operation = args[0] == "update" ? RuntimeOperation.Update : RuntimeOperation.Install;
        LocalRuntime.Prepare(rid, path, archive, offline, dryRun, operation);
        if (dryRun || rid != RuntimeInformation.RuntimeIdentifier)
        {
            return 0;
        }

        return Doctor(path);
    }

    private static string DefaultDirectory(string rid) => Path.Combine("heif", rid);

    private static int Doctor(string? directory = null)
    {
        if (directory is null && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("HEIF_LIBRARY_PATH")))
        {
            directory = DefaultDirectory(RuntimeInformation.RuntimeIdentifier);
        }

        if (directory is not null)
        {
            Environment.SetEnvironmentVariable("HEIF_LIBRARY_PATH", HeifRuntime.RequireLibraryFile(directory));
        }

        Console.WriteLine($"Library: {HeifRuntime.LibraryName}");
        Console.WriteLine($"libheif {HeifRuntime.Version}");
        Console.WriteLine($"HEVC decoder: {HeifRuntime.CanDecode}");
        Console.WriteLine($"HEVC encoder: {HeifRuntime.CanEncode}");
        if (!HeifRuntime.CanDecode || !HeifRuntime.CanEncode)
        {
            throw new InvalidOperationException("Both HEVC codecs are required for full support. Check installed plugins and HEIF_PLUGIN_PATH.");
        }

        using HeifHandle context = new(NativeMethods.heif_context_alloc(), HandleKind.Context);
        NativeMethods.heif_context_get_encoder_for_format(context, NativeMethods.Hevc, out IntPtr pointer).ThrowIfError("Get HEVC encoder");
        using HeifHandle encoder = new(pointer, HandleKind.Encoder);
        Console.WriteLine($"Default encoder: {Marshal.PtrToStringUTF8(heif_encoder_get_name(encoder))}");
        return 0;
    }

    [DllImport(NativeMethods.Library, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr heif_encoder_get_name(HeifHandle encoder);
}
