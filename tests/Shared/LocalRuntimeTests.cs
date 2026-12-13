using ImageSharp.Heif.Tools;

namespace ImageSharp.Heif.Tests;

[Trait("Category", "Unit")]
public sealed class LocalRuntimeTests
{
    [Theory]
    [InlineData("linux-x64", "libheif.so.1", 5)]
    [InlineData("win-x64", "libheif.dll", 8)]
    public void ManifestPinsArchivesAndOnlyAllowsFlatRuntimeFiles(string rid, string main, int count)
    {
        RuntimeSource source = RuntimeSource.For(rid);
        Uri uri = new(source.Url);
        Assert.Equal("https", uri.Scheme);
        Assert.Equal("files.pythonhosted.org", uri.Host);
        Assert.Equal(32, Convert.FromHexString(source.Sha256).Length);
        Assert.Equal(count, source.Files.Length);
        Assert.Equal(count, source.Files.Select(item => item.File).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(source.Files, item => item.File == main);
        Assert.Contains(source.Files, item => item.File == "LICENSES_bundled.txt");
        foreach (RuntimeFile file in source.Files)
        {
            Assert.Equal(32, Convert.FromHexString(file.Sha256).Length);
            Assert.Matches(@"^[A-Za-z0-9][A-Za-z0-9._+\-]+$", file.File);
        }
    }

    [Fact]
    public void DryRunDoesNotCreateDirectoryOrReadTheArchive()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        LocalRuntime.Prepare("win-x64", path, "missing.whl", offline: true, dryRun: true);
        Assert.False(Directory.Exists(path));
    }

    [Fact]
    public void UnsupportedRuntimeIsRejectedBeforeWriting()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Assert.Throws<NotSupportedException>(() => LocalRuntime.Prepare("linux-musl-x64", path, null, offline: true));
        Assert.False(Directory.Exists(path));
    }

    [Fact]
    public void InstallRefusesConflictingFilesBeforeReadingTheArchive()
    {
        DirectoryInfo temp = Directory.CreateTempSubdirectory();
        try
        {
            string target = Path.Combine(temp.FullName, "libheif.dll");
            File.WriteAllText(target, "custom build");
            var error = Assert.Throws<InvalidOperationException>(() =>
                LocalRuntime.Prepare("win-x64", temp.FullName, "missing.whl", offline: true));

            Assert.Contains("heif update", error.Message);
            Assert.Equal("custom build", File.ReadAllText(target));
            Assert.False(File.Exists(Path.Combine(temp.FullName, "LICENSES_bundled.txt")));
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }

    [Fact]
    public void OfflineColdCacheFailsAndCorruptArchiveCannotOverwriteFiles()
    {
        DirectoryInfo temp = Directory.CreateTempSubdirectory();
        try
        {
            string target = Path.Combine(temp.FullName, "libheif.dll");
            string archive = Path.Combine(temp.FullName, "bad.whl");
            File.WriteAllText(target, "previous file");
            File.WriteAllText(archive, "invalid bytes");

            Assert.Throws<InvalidOperationException>(() =>
                LocalRuntime.Prepare("win-x64", temp.FullName, null, offline: true, operation: RuntimeOperation.BuildCache));
            Assert.Throws<InvalidDataException>(() =>
                LocalRuntime.Prepare("win-x64", temp.FullName, archive, offline: true, operation: RuntimeOperation.Update));
            Assert.Equal("previous file", File.ReadAllText(target));
            Assert.False(File.Exists(Path.Combine(temp.FullName, ".heif-files")));
        }
        finally
        {
            temp.Delete(recursive: true);
        }
    }
}
