namespace Ncm2Mp3.Core;

public sealed class ConversionRunner
{
    private readonly INativeNcmDump _native;
    private readonly IAudioTranscoder? _transcoder;

    public ConversionRunner(INativeNcmDump native, IAudioTranscoder? transcoder = null)
    {
        _native = native;
        _transcoder = transcoder;
    }

    public async Task<IReadOnlyList<ConversionResult>> RunAsync(
        IReadOnlyList<ConversionItem> items,
        ConversionOptions options,
        IProgress<ConversionItem>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var results = new List<ConversionResult>();
        var parallelism = Math.Clamp(options.MaxParallelism, 1, 4);
        using var gate = new SemaphoreSlim(parallelism);
        var sync = new object();

        var tasks = items.Select(async item =>
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                var result = await Task.Run(() => ConvertOne(item, options, progress, cancellationToken), cancellationToken)
                    .ConfigureAwait(false);
                lock (sync)
                {
                    results.Add(result);
                }
            }
            finally
            {
                gate.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);
        return results.OrderBy(result => result.Item.SourcePath, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private ConversionResult ConvertOne(
        ConversionItem item,
        ConversionOptions options,
        IProgress<ConversionItem>? progress,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(item.OutputDirectory);
        ReportProgress(progress, item, 25, "正在解析 NCM 文件");

        try
        {
            var existing = FindExistingOutput(item.SourcePath, item.OutputDirectory, options.OutputFormat);
            if (options.SkipExisting && existing is not null)
            {
                var skipped = item.WithStatus("Skipped", 100, existing);
                progress?.Report(skipped);
                return new ConversionResult(skipped, true, existing, null);
            }

            var outputPath = _native.Convert(item.SourcePath, item.OutputDirectory, options.FixMetadata);
            ReportProgress(progress, item, options.OutputFormat == AudioOutputFormat.Original ? 80 : 50, outputPath);
            if (NeedsTranscode(outputPath, options.OutputFormat))
            {
                var originalOutput = outputPath;
                outputPath = (_transcoder ?? new FfmpegAudioTranscoder()).Convert(
                    outputPath,
                    options,
                    percent => ReportProgress(progress, item, 50 + percent / 2, "正在 ffmpeg 转码"));

                ReportProgress(progress, item, 95, outputPath);
                if (File.Exists(originalOutput) &&
                    !string.Equals(originalOutput, outputPath, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(originalOutput);
                }
            }
            else if (options.OutputFormat != AudioOutputFormat.Original)
            {
                ReportProgress(progress, item, 95, outputPath);
            }

            if (options.RemoveSourceAfterSuccess && File.Exists(item.SourcePath))
            {
                File.Delete(item.SourcePath);
            }

            var done = item.WithStatus("Done", 100, outputPath);
            progress?.Report(done);
            return new ConversionResult(done, true, outputPath, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var failed = item.WithStatus("Failed", 100, ex.Message);
            progress?.Report(failed);
            return new ConversionResult(failed, false, null, ex.Message);
        }
    }

    public static string? FindExistingOutput(string sourcePath, string outputDirectory, AudioOutputFormat outputFormat = AudioOutputFormat.Original)
    {
        var stem = Path.GetFileNameWithoutExtension(sourcePath);
        string[] candidates = outputFormat == AudioOutputFormat.Original
            ? [".mp3", ".flac", ".m4a", ".opus", ".wav"]
            : [GetExtension(outputFormat)];

        foreach (var extension in candidates)
        {
            var path = Path.Combine(outputDirectory, stem + extension);
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private static string GetExtension(AudioOutputFormat format) => format switch
    {
        AudioOutputFormat.Flac => ".flac",
        AudioOutputFormat.Mp3 => ".mp3",
        AudioOutputFormat.Aac => ".m4a",
        AudioOutputFormat.Opus => ".opus",
        AudioOutputFormat.Wav => ".wav",
        _ => ".mp3"
    };

    private static bool NeedsTranscode(string outputPath, AudioOutputFormat targetFormat)
    {
        if (targetFormat == AudioOutputFormat.Original)
        {
            return false;
        }

        return !string.Equals(
            Path.GetExtension(outputPath),
            GetExtension(targetFormat),
            StringComparison.OrdinalIgnoreCase);
    }

    private static void ReportProgress(
        IProgress<ConversionItem>? progress,
        ConversionItem item,
        int percent,
        string? message = null)
    {
        progress?.Report(item.WithStatus("Converting", Math.Clamp(percent, 0, 100), message));
    }
}
