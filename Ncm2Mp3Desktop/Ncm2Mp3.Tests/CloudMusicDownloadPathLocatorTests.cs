using Ncm2Mp3.Core;

namespace Ncm2Mp3.Tests;

[TestClass]
public sealed class CloudMusicDownloadPathLocatorTests
{
    [TestMethod]
    public void FindBestDirectory_PrefersExistingFolderWithNcmFiles()
    {
        using var temp = new TempFolder();
        var emptyCloudMusic = temp.Folder("Music", "CloudMusic");
        var populatedCloudMusic = temp.Folder("Documents", "NetEase", "CloudMusic");
        File.WriteAllText(Path.Combine(populatedCloudMusic, "song.ncm"), "ncm");

        var found = CloudMusicDownloadPathLocator.FindBestDirectory([emptyCloudMusic, populatedCloudMusic]);

        Assert.AreEqual(populatedCloudMusic, found);
    }

    [TestMethod]
    public void FindBestDirectory_FallsBackToFirstExistingCandidate()
    {
        using var temp = new TempFolder();
        var cloudMusic = temp.Folder("Music", "CloudMusic");
        var missing = Path.Combine(temp.Path, "missing");

        var found = CloudMusicDownloadPathLocator.FindBestDirectory([missing, cloudMusic]);

        Assert.AreEqual(cloudMusic, found);
    }

    private sealed class TempFolder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        public TempFolder()
        {
            Directory.CreateDirectory(Path);
        }

        public string Folder(params string[] parts)
        {
            var folder = System.IO.Path.Combine([Path, .. parts]);
            Directory.CreateDirectory(folder);
            return folder;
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
