using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;

namespace ImageSharp.Heif.Tools;

internal sealed record RuntimeFile(string Entry, string File, string Sha256);

internal sealed record RuntimeSource(string Url, string Sha256, RuntimeFile[] Files)
{
    internal static RuntimeSource For(string rid)
    {
        using Stream data = typeof(RuntimeSource).Assembly.GetManifestResourceStream("Heif.Runtimes.json")!;
        var sources = JsonSerializer.Deserialize<Dictionary<string, RuntimeSource>>(data, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        return sources.TryGetValue(rid, out RuntimeSource? source)
            ? source
            : throw new NotSupportedException($"Unsupported HEIF runtime '{rid}'. Use win-x64 or linux-x64.");
    }
}

internal enum RuntimeOperation
{
    Install,
    Update,
    BuildCache
}

internal static class LocalRuntime
{
    internal static void Prepare(
        string rid,
        string path,
        string? archive,
        bool offline,
        bool dryRun = false,
        RuntimeOperation operation = RuntimeOperation.Install)
    {
        RuntimeSource source = RuntimeSource.For(rid);
        path = Path.GetFullPath(path);
        if (dryRun)
        {
            Console.WriteLine($"HEIF {rid} -> {path}");
            Console.WriteLine($"Source: {archive ?? (offline ? "cache only" : source.Url)}");
            Console.WriteLine($"SHA-256: {source.Sha256}");
            foreach (RuntimeFile file in source.Files)
            {
                Console.WriteLine(file.File);
            }

            return;
        }

        Directory.CreateDirectory(path);
        using FileStream guard = LockDirectory(path);
        bool overwrite = operation is RuntimeOperation.Update or RuntimeOperation.BuildCache;
        bool missing = false;
        foreach (RuntimeFile file in source.Files)
        {
            string destination = Path.Combine(path, file.File);
            if (Matches(destination, file.Sha256))
            {
                continue;
            }

            if (Directory.Exists(destination))
            {
                throw new IOException($"Expected a file but found a directory at '{destination}'.");
            }

            if (!overwrite && File.Exists(destination))
            {
                throw new InvalidOperationException($"Refusing to overwrite '{destination}'. Choose a different directory or run 'heif update' to replace the installed files.");
            }

            missing = true;
        }

        if (missing)
        {
            byte[] data = ReadArchive(source, archive, offline);
            if (!Matches(SHA256.HashData(data), source.Sha256))
            {
                throw new InvalidDataException($"SHA-256 mismatch for {rid}. No runtime files were installed.");
            }

            Extract(source, path, data, overwrite);
            Console.WriteLine($"HEIF: prepared {rid} in {path} (Pillow-HEIF 1.9.0, libheif, libde265, x265).");
        }

        if (operation != RuntimeOperation.BuildCache)
        {
            return;
        }

        // MSBuild copies only the allowlisted files, even when the cache also holds other files.
        string index = Path.Combine(path, ".heif-files");
        string contents = string.Join('\n', source.Files.Select(file => file.File)) + "\n";
        if (!File.Exists(index) || File.ReadAllText(index) != contents)
        {
            File.WriteAllText(index, contents);
        }
    }

    private static FileStream LockDirectory(string path)
    {
        // Inner builds for different target frameworks can share one RID cache.
        long start = Environment.TickCount64;
        while (true)
        {
            try
            {
                return new FileStream(Path.Combine(path, ".heif.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (Environment.TickCount64 - start < 120_000)
            {
                Thread.Sleep(150);
            }
        }
    }

    private static bool Matches(string path, string expected)
    {
        if (!File.Exists(path))
        {
            return false;
        }

        using FileStream stream = File.OpenRead(path);
        return Matches(SHA256.HashData(stream), expected);
    }

    private static bool Matches(byte[] hash, string expected) =>
        Convert.ToHexString(hash).Equals(expected, StringComparison.OrdinalIgnoreCase);

    private static byte[] ReadArchive(RuntimeSource source, string? archive, bool offline)
    {
        const int maxSize = 16 * 1024 * 1024;
        if (!string.IsNullOrWhiteSpace(archive))
        {
            string file = Directory.Exists(archive) ? Path.Combine(archive, Path.GetFileName(source.Url)) : archive;
            Console.WriteLine($"HEIF: reading local archive {file}");
            if (new FileInfo(file).Length > maxSize)
            {
                throw new InvalidDataException("HEIF archive exceeds the size limit.");
            }

            return File.ReadAllBytes(file);
        }

        if (offline)
        {
            throw new InvalidOperationException("HEIF cache missing or invalid in offline mode. Provide HeifNativeArchive or use HeifNativeDirectory without HeifAutoInstall.");
        }

        Console.WriteLine($"HEIF: downloading {source.Url}");
        using HttpClient client = new(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(90),
            MaxResponseContentBufferSize = maxSize,
        };
        return client.GetByteArrayAsync(source.Url).GetAwaiter().GetResult();
    }

    private static void Extract(RuntimeSource source, string directory, byte[] data, bool overwrite)
    {
        string staging = Path.Combine(directory, ".tmp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        try
        {
            using ZipArchive archive = new(new MemoryStream(data, writable: false), ZipArchiveMode.Read);
            foreach (RuntimeFile file in source.Files)
            {
                ZipArchiveEntry entry = archive.GetEntry(file.Entry) ?? throw new InvalidDataException($"Missing {file.Entry}.");
                string temp = Path.Combine(staging, file.File);
                entry.ExtractToFile(temp);
                if (!Matches(temp, file.Sha256))
                {
                    throw new InvalidDataException($"SHA-256 mismatch for {file.File}.");
                }
            }

            foreach (RuntimeFile file in source.Files)
            {
                string dest = Path.Combine(directory, file.File);
                if (!Matches(dest, file.Sha256))
                {
                    File.Move(Path.Combine(staging, file.File), dest, overwrite);
                    File.SetLastWriteTimeUtc(dest, DateTime.UtcNow);
                }
            }
        }
        finally
        {
            Directory.Delete(staging, recursive: true);
        }
    }
}
