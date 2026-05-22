using Ncm2Mp3.Core;

namespace Ncm2Mp3.Tests;

[TestClass]
public sealed class NcmFilePlannerTests
{
    [TestMethod]
    public void BuildItems_UsesOnlyNcmFilesFromExplicitFileList()
    {
        using var temp = new TempFolder();
        var first = temp.File("a.ncm");
        var second = temp.File("b.txt");

        var planner = new NcmFilePlanner();
        var items = planner.BuildItems(
            new ConversionSource([first, second], null),
            ConversionOptions.Default);

        Assert.HasCount(1, items);
        Assert.AreEqual(first, items[0].SourcePath);
        Assert.AreEqual(temp.Path, items[0].OutputDirectory);
    }

    [TestMethod]
    public void BuildItems_WhenRecursivePreservesRelativeOutputFolders()
    {
        using var temp = new TempFolder();
        var sourceRoot = temp.Folder("input");
        var nested = Directory.CreateDirectory(Path.Combine(sourceRoot, "album", "disc1")).FullName;
        var file = temp.File(Path.Combine("input", "album", "disc1", "song.ncm"));
        var outputRoot = temp.Folder("out");

        var options = ConversionOptions.Default with
        {
            OutputMode = OutputMode.CustomFolder,
            OutputDirectory = outputRoot,
            Recursive = true,
            PreserveDirectoryStructure = true
        };

        var planner = new NcmFilePlanner();
        var items = planner.BuildItems(new ConversionSource([], sourceRoot), options);

        Assert.HasCount(1, items);
        Assert.AreEqual(file, items[0].SourcePath);
        Assert.AreEqual(Path.Combine(outputRoot, "album", "disc1"), items[0].OutputDirectory);
        Assert.AreEqual(nested, Path.GetDirectoryName(file));
    }

    [TestMethod]
    public void BuildItems_DeDuplicatesFilesCaseInsensitively()
    {
        using var temp = new TempFolder();
        var file = temp.File("same.ncm");

        var planner = new NcmFilePlanner();
        var items = planner.BuildItems(
            new ConversionSource([file, file.ToUpperInvariant()], null),
            ConversionOptions.Default);

        Assert.HasCount(1, items);
    }

    private sealed class TempFolder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        public TempFolder()
        {
            Directory.CreateDirectory(Path);
        }

        public string Folder(string relativePath)
        {
            var folder = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(folder);
            return folder;
        }

        public string File(string relativePath)
        {
            var file = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file)!);
            System.IO.File.WriteAllText(file, "test");
            return file;
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                Directory.Delete(Path, recursive: true);
            }
        }
    }
}

