namespace Ncm2Mp3.Core;

public enum AudioOutputFormat
{
    Original,
    Flac,
    Mp3,
    Aac,
    Opus,
    Wav
}

public enum OutputMode
{
    SameAsSource,
    CustomFolder
}

public enum ChannelMode
{
    Original,
    Stereo,
    Mono
}

public sealed record FfmpegOptions(
    int? BitrateKbps,
    int? SampleRateHz,
    ChannelMode ChannelMode,
    int FlacCompressionLevel)
{
    public static FfmpegOptions Default { get; } = new(
        BitrateKbps: null,
        SampleRateHz: null,
        ChannelMode: ChannelMode.Original,
        FlacCompressionLevel: 5);
}

public sealed record ConversionOptions(
    OutputMode OutputMode,
    string? OutputDirectory,
    bool Recursive,
    bool RemoveSourceAfterSuccess,
    bool FixMetadata,
    bool PreserveDirectoryStructure,
    bool SkipExisting,
    int MaxParallelism,
    AudioOutputFormat OutputFormat,
    FfmpegOptions Ffmpeg)
{
    public static ConversionOptions Default { get; } = new(
        OutputMode.SameAsSource,
        null,
        Recursive: false,
        RemoveSourceAfterSuccess: false,
        FixMetadata: true,
        PreserveDirectoryStructure: true,
        SkipExisting: false,
        MaxParallelism: 1,
        OutputFormat: AudioOutputFormat.Original,
        Ffmpeg: FfmpegOptions.Default);
}

public sealed record ConversionSource(
    IReadOnlyList<string> Files,
    string? Directory);

public sealed record ConversionItem(
    string SourcePath,
    string OutputDirectory,
    string DisplayName,
    string Status,
    int Progress,
    string? Message = null)
{
    public ConversionItem WithStatus(string status, int progress, string? message = null) =>
        this with { Status = status, Progress = progress, Message = message };
}

public sealed record ConversionResult(
    ConversionItem Item,
    bool Success,
    string? OutputPath,
    string? ErrorMessage);
