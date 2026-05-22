namespace Ncm2Mp3.Core;

public static class CloudMusicDownloadPathLocator
{
    public static string? FindBestDirectory(IEnumerable<string> candidates)
    {
        var existing = candidates
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(Directory.Exists)
            .ToList();

        return existing.FirstOrDefault(ContainsNcmFiles)
            ?? existing.FirstOrDefault();
    }

    public static string? FindBestDirectory()
    {
        return FindBestDirectory(GetDefaultCandidates());
    }

    public static IReadOnlyList<string> GetDefaultCandidates()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var myMusic = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        var candidates = new List<string>();
        Add(candidates, Path.Combine(myMusic, "CloudMusic"));
        Add(candidates, Path.Combine(myMusic, "Netease", "CloudMusic"));
        Add(candidates, Path.Combine(documents, "NetEase", "CloudMusic"));
        Add(candidates, Path.Combine(documents, "CloudMusic"));
        Add(candidates, Path.Combine(userProfile, "Music", "CloudMusic"));
        Add(candidates, Path.Combine(userProfile, "Documents", "NetEase", "CloudMusic"));
        Add(candidates, Path.Combine(localAppData, "Netease", "CloudMusic"));

        foreach (var drive in DriveInfo.GetDrives().Where(drive => drive.IsReady))
        {
            Add(candidates, Path.Combine(drive.RootDirectory.FullName, "CloudMusic"));
            Add(candidates, Path.Combine(drive.RootDirectory.FullName, "NetEase", "CloudMusic"));
        }

        return candidates;
    }

    private static void Add(List<string> candidates, string path)
    {
        if (!string.IsNullOrWhiteSpace(path) &&
            !candidates.Contains(path, StringComparer.OrdinalIgnoreCase))
        {
            candidates.Add(path);
        }
    }

    private static bool ContainsNcmFiles(string path)
    {
        try
        {
            return Directory.EnumerateFiles(path, "*.ncm", SearchOption.AllDirectories).Any();
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
