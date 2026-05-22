using System.Diagnostics;

namespace Ncm2Mp3.Core;

public interface IAudioTranscoder
{
    string Convert(string inputPath, ConversionOptions options, Action<int>? reportProgress = null);
}

public sealed class FfmpegAudioTranscoder : IAudioTranscoder
{
    private readonly string _ffmpegPath;

    public FfmpegAudioTranscoder()
    {
        _ffmpegPath = ResolveFfmpegPath()
            ?? throw new InvalidOperationException("Transcoding requires ffmpeg.exe. Put ffmpeg.exe next to the app or add it to PATH.");
    }

    public string Convert(string inputPath, ConversionOptions options, Action<int>? reportProgress = null)
    {
        var outputPath = BuildOutputPath(inputPath, options.OutputFormat);
        if (File.Exists(outputPath))
        {
            File.Delete(outputPath);
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = _ffmpegPath,
            Arguments = FfmpegArgumentBuilder.Build(inputPath, outputPath, options),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start ffmpeg.");

        var errorLog = new List<string>();
        var duration = TimeSpan.Zero;

        process.OutputDataReceived += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Data))
            {
                return;
            }

            if (TryParseProgress(e.Data, duration, out var percent))
            {
                reportProgress?.Invoke(percent);
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (string.IsNullOrWhiteSpace(e.Data))
            {
                return;
            }

            lock (errorLog)
            {
                errorLog.Add(e.Data);
            }

            if (duration == TimeSpan.Zero && TryParseDuration(e.Data, out var parsedDuration))
            {
                duration = parsedDuration;
            }
        };

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        process.WaitForExit();

        if (process.ExitCode != 0 || !File.Exists(outputPath))
        {
            var error = FormatError(errorLog);
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(error)
                ? "ffmpeg failed to create the target file."
                : error.Trim());
        }

        return outputPath;
    }

    public static string BuildOutputPath(string inputPath, AudioOutputFormat format)
    {
        var extension = format switch
        {
            AudioOutputFormat.Flac => ".flac",
            AudioOutputFormat.Mp3 => ".mp3",
            AudioOutputFormat.Aac => ".m4a",
            AudioOutputFormat.Opus => ".opus",
            AudioOutputFormat.Wav => ".wav",
            _ => Path.GetExtension(inputPath)
        };

        return Path.ChangeExtension(inputPath, extension);
    }

    private static string? ResolveFfmpegPath()
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "ffmpeg.exe"),
            Path.Combine(Environment.CurrentDirectory, "ffmpeg.exe")
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathValue))
        {
            return null;
        }

        foreach (var segment in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(segment.Trim(), "ffmpeg.exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static bool TryParseDuration(string line, out TimeSpan duration)
    {
        duration = TimeSpan.Zero;
        var marker = "Duration:";
        var start = line.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return false;
        }

        var value = line[(start + marker.Length)..].Split(',', StringSplitOptions.TrimEntries)[0];
        return TimeSpan.TryParse(value, out duration) && duration > TimeSpan.Zero;
    }

    private static bool TryParseProgress(string line, TimeSpan duration, out int percent)
    {
        percent = 0;
        if (duration <= TimeSpan.Zero || !line.StartsWith("out_time_ms=", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var raw = line["out_time_ms=".Length..];
        if (!long.TryParse(raw, out var microseconds) || microseconds <= 0)
        {
            return false;
        }

        var current = TimeSpan.FromMilliseconds(microseconds / 1000D);
        percent = Math.Clamp((int)Math.Round(current.TotalMilliseconds / duration.TotalMilliseconds * 100D), 0, 100);
        return true;
    }

    private static string FormatError(IEnumerable<string> lines)
    {
        var materialized = lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();

        if (materialized.Count == 0)
        {
            return string.Empty;
        }

        var focused = materialized
            .Where(line =>
                line.Contains("Error", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("Invalid", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("Could not", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("failed", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("unsupported", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var source = focused.Count > 0 ? focused : materialized.TakeLast(Math.Min(8, materialized.Count)).ToList();
        return string.Join(Environment.NewLine, source);
    }
}

public static class FfmpegArgumentBuilder
{
    public static string Build(string inputPath, string outputPath, ConversionOptions options)
    {
        var preserveCoverArt = SupportsAttachedCover(options.OutputFormat);
        var parts = new List<string>
        {
            "-y",
            "-analyzeduration", "100M",
            "-probesize", "100M",
            "-i", Quote(inputPath),
            "-map", "0:a:0",
            "-map_metadata", "0"
        };

        if (preserveCoverArt)
        {
            parts.AddRange(["-map", "0:v?"]);
        }
        else
        {
            parts.Add("-vn");
        }

        parts.AddRange([
            "-progress", "pipe:1",
            "-nostats"
        ]);

        AppendCodec(parts, options);
        AppendCoverArtOptions(parts, options, preserveCoverArt);
        AppendAudioOptions(parts, options);

        parts.Add(Quote(outputPath));
        return string.Join(" ", parts);
    }

    private static void AppendCodec(List<string> parts, ConversionOptions options)
    {
        switch (options.OutputFormat)
        {
            case AudioOutputFormat.Flac:
                parts.AddRange(["-c:a", "flac", "-compression_level", options.Ffmpeg.FlacCompressionLevel.ToString()]);
                break;
            case AudioOutputFormat.Mp3:
                parts.AddRange(["-c:a", "libmp3lame"]);
                break;
            case AudioOutputFormat.Aac:
                parts.AddRange(["-c:a", "aac"]);
                break;
            case AudioOutputFormat.Opus:
                parts.AddRange(["-c:a", "libopus"]);
                break;
            case AudioOutputFormat.Wav:
                parts.AddRange(["-c:a", "pcm_s16le"]);
                break;
        }
    }

    private static void AppendCoverArtOptions(List<string> parts, ConversionOptions options, bool preserveCoverArt)
    {
        if (!preserveCoverArt)
        {
            return;
        }

        parts.AddRange(["-c:v", "copy"]);

        if (options.OutputFormat is AudioOutputFormat.Aac or AudioOutputFormat.Flac)
        {
            parts.AddRange(["-disposition:v", "attached_pic"]);
        }

        if (options.OutputFormat == AudioOutputFormat.Mp3)
        {
            parts.AddRange(["-id3v2_version", "3"]);
        }
    }

    private static void AppendAudioOptions(List<string> parts, ConversionOptions options)
    {
        if (options.Ffmpeg.BitrateKbps is int bitrate &&
            options.OutputFormat is AudioOutputFormat.Mp3 or AudioOutputFormat.Aac or AudioOutputFormat.Opus)
        {
            parts.AddRange(["-b:a", $"{bitrate}k"]);
        }

        if (options.Ffmpeg.SampleRateHz is int sampleRate)
        {
            parts.AddRange(["-ar", sampleRate.ToString()]);
        }

        if (options.Ffmpeg.ChannelMode == ChannelMode.Stereo)
        {
            parts.AddRange(["-ac", "2"]);
        }
        else if (options.Ffmpeg.ChannelMode == ChannelMode.Mono)
        {
            parts.AddRange(["-ac", "1"]);
        }
    }

    private static bool SupportsAttachedCover(AudioOutputFormat format) =>
        format is AudioOutputFormat.Flac or AudioOutputFormat.Mp3 or AudioOutputFormat.Aac;

    private static string Quote(string value) => $"\"{value}\"";
}
