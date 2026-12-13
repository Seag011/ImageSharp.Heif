using System.Runtime.InteropServices;
using ImageSharp.Heif.Tools;

namespace ImageSharp.Heif.Tests;

public sealed class NativeRuntimeFixture
{
    public string? LibraryPath { get; }

    public NativeRuntimeFixture()
    {
        string? configured = Environment.GetEnvironmentVariable("HEIF_LIBRARY_PATH");
        if (!string.IsNullOrEmpty(configured))
        {
            LibraryPath = configured;
            return;
        }

        string? directory = Setting("HeifNativeDirectory");
        if (string.IsNullOrWhiteSpace(directory))
        {
            if (!string.Equals(Setting("HeifAutoInstall"), "true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string rid = RuntimeInformation.RuntimeIdentifier;
            string cache = Setting("HeifNativeCache") ?? Path.Combine(AppContext.BaseDirectory, "heif");
            directory = Path.GetFullPath(Path.Combine(cache, rid));
            bool offline = string.Equals(Setting("HeifOffline"), "true", StringComparison.OrdinalIgnoreCase);
            LocalRuntime.Prepare(rid, directory, Setting("HeifNativeArchive"), offline, operation: RuntimeOperation.BuildCache);
        }

        // The resolver keeps the loaded library for the process lifetime. Restore the host environment immediately.
        LibraryPath = HeifRuntime.RequireLibraryFile(directory);
        try
        {
            Environment.SetEnvironmentVariable("HEIF_LIBRARY_PATH", LibraryPath);
            _ = HeifRuntime.Version;
        }
        finally
        {
            Environment.SetEnvironmentVariable("HEIF_LIBRARY_PATH", configured);
        }
    }

    private static string? Setting(string name) =>
        Environment.GetEnvironmentVariable(name) ?? AppContext.GetData(name)?.ToString();
}
