namespace Ncm2Mp3.Core;

public sealed class NcmFilePlanner
{
    public IReadOnlyList<ConversionItem> BuildItems(ConversionSource source, ConversionOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);

        var candidates = new List<string>();
        candidates.AddRange(source.Files.Where(IsNcmFile));

        if (!string.IsNullOrWhiteSpace(source.Directory) && Directory.Exists(source.Directory))
        {
            var search = options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            candidates.AddRange(Directory.EnumerateFiles(source.Directory, "*.ncm", search));
        }

        var distinct = candidates
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return distinct
            .Select(path => CreateItem(path, source.Directory, options))
            .ToList();
    }

    private static ConversionItem CreateItem(string sourcePath, string? rootDirectory, ConversionOptions options)
    {
        var outputDirectory = ResolveOutputDirectory(sourcePath, rootDirectory, options);
        return new ConversionItem(
            sourcePath,
            outputDirectory,
            Path.GetFileName(sourcePath),
            "Waiting",
            0);
    }

    private static string ResolveOutputDirectory(string sourcePath, string? rootDirectory, ConversionOptions options)
    {
        if (options.OutputMode == OutputMode.SameAsSource || string.IsNullOrWhiteSpace(options.OutputDirectory))
        {
            return Path.GetDirectoryName(sourcePath) ?? Environment.CurrentDirectory;
        }

        if (options.Recursive &&
            options.PreserveDirectoryStructure &&
            !string.IsNullOrWhiteSpace(rootDirectory))
        {
            var relative = Path.GetRelativePath(rootDirectory, Path.GetDirectoryName(sourcePath) ?? rootDirectory);
            return relative == "."
                ? options.OutputDirectory
                : Path.Combine(options.OutputDirectory, relative);
        }

        return options.OutputDirectory;
    }

    private static bool IsNcmFile(string path) =>
        File.Exists(path) &&
        string.Equals(Path.GetExtension(path), ".ncm", StringComparison.OrdinalIgnoreCase);
}

