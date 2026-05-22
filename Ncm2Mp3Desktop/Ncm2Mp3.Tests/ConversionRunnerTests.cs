using Ncm2Mp3.Core;

namespace Ncm2Mp3.Tests;

[TestClass]
public sealed class ConversionRunnerTests
{
    [TestMethod]
    public async Task RunAsync_UsesTranscoderWhenTargetFormatIsMp3()
    {
        using var temp = new TempFolder();
        var source = temp.File("track.ncm");
        var outputDir = temp.Folder("out");
        var nativeOutput = Path.Combine(outputDir, "track.flac");
        File.WriteAllText(nativeOutput, "flac");

        var native = new FakeNativeNcmDump(nativeOutput);
        var transcoder = new FakeAudioTranscoder(Path.Combine(outputDir, "track.mp3"));
        var runner = new ConversionRunner(native, transcoder);

        var options = ConversionOptions.Default with
        {
            OutputFormat = AudioOutputFormat.Mp3,
            Ffmpeg = FfmpegOptions.Default with { BitrateKbps = 320 }
        };
        var item = new ConversionItem(source, outputDir, "track.ncm", "Waiting", 0);

        var results = await runner.RunAsync([item], options);

        Assert.HasCount(1, results);
        Assert.IsTrue(transcoder.WasCalled);
        Assert.AreEqual(".mp3", Path.GetExtension(results[0].OutputPath));
    }

    [TestMethod]
    public async Task RunAsync_SkipsTranscoderWhenNativeOutputAlreadyMatchesRequestedFormat()
    {
        using var temp = new TempFolder();
        var source = temp.File("track.ncm");
        var outputDir = temp.Folder("out");
        var nativeOutput = Path.Combine(outputDir, "track.mp3");
        File.WriteAllText(nativeOutput, "mp3");

        var native = new FakeNativeNcmDump(nativeOutput);
        var transcoder = new FakeAudioTranscoder(Path.Combine(outputDir, "track.mp3"));
        var runner = new ConversionRunner(native, transcoder);

        var options = ConversionOptions.Default with
        {
            OutputFormat = AudioOutputFormat.Mp3,
            Ffmpeg = FfmpegOptions.Default with { BitrateKbps = 320 }
        };
        var item = new ConversionItem(source, outputDir, "track.ncm", "Waiting", 0);

        var results = await runner.RunAsync([item], options);

        Assert.HasCount(1, results);
        Assert.IsFalse(transcoder.WasCalled);
        Assert.AreEqual(nativeOutput, results[0].OutputPath);
        Assert.IsTrue(File.Exists(nativeOutput));
    }

    [TestMethod]
    public async Task RunAsync_ReportsIntermediateProgressDuringTranscode()
    {
        using var temp = new TempFolder();
        var source = temp.File("track.ncm");
        var outputDir = temp.Folder("out");
        var nativeOutput = Path.Combine(outputDir, "track.flac");
        File.WriteAllText(nativeOutput, "flac");

        var native = new FakeNativeNcmDump(nativeOutput);
        var transcoder = new FakeAudioTranscoder(Path.Combine(outputDir, "track.m4a"), [0, 50, 100]);
        var runner = new ConversionRunner(native, transcoder);
        var reports = new List<ConversionItem>();

        var options = ConversionOptions.Default with
        {
            OutputFormat = AudioOutputFormat.Aac,
            Ffmpeg = FfmpegOptions.Default with { BitrateKbps = 256 }
        };
        var item = new ConversionItem(source, outputDir, "track.ncm", "Waiting", 0);

        await runner.RunAsync([item], options, new CollectingProgress(reports));

        CollectionAssert.Contains(reports.Select(report => report.Progress).ToList(), 25);
        CollectionAssert.Contains(reports.Select(report => report.Progress).ToList(), 50);
        Assert.IsTrue(reports.Any(report => report.Progress > 50 && report.Progress < 100));
        Assert.AreEqual(100, reports[^1].Progress);
    }

    [TestMethod]
    public void FindExistingOutput_PrefersRequestedExtension()
    {
        using var temp = new TempFolder();
        var source = temp.File("song.ncm");
        var outputDir = temp.Folder("out");
        File.WriteAllText(Path.Combine(outputDir, "song.mp3"), "mp3");
        File.WriteAllText(Path.Combine(outputDir, "song.flac"), "flac");

        var output = ConversionRunner.FindExistingOutput(source, outputDir, AudioOutputFormat.Flac);

        Assert.AreEqual(Path.Combine(outputDir, "song.flac"), output);
    }

    [TestMethod]
    public void Build_UsesCodecAndCompressionSettingsForFlac()
    {
        var options = ConversionOptions.Default with
        {
            OutputFormat = AudioOutputFormat.Flac,
            Ffmpeg = FfmpegOptions.Default with
            {
                SampleRateHz = 48000,
                ChannelMode = ChannelMode.Stereo,
                FlacCompressionLevel = 8
            }
        };

        var args = FfmpegArgumentBuilder.Build("input.mp3", "output.flac", options);

        StringAssert.Contains(args, "-c:a flac");
        StringAssert.Contains(args, "-compression_level 8");
        StringAssert.Contains(args, "-ar 48000");
        StringAssert.Contains(args, "-ac 2");
    }

    [TestMethod]
    public void Build_UsesBitrateForAac()
    {
        var options = ConversionOptions.Default with
        {
            OutputFormat = AudioOutputFormat.Aac,
            Ffmpeg = FfmpegOptions.Default with { BitrateKbps = 256 }
        };

        var args = FfmpegArgumentBuilder.Build("input.flac", "output.m4a", options);

        StringAssert.Contains(args, "-analyzeduration 100M");
        StringAssert.Contains(args, "-probesize 100M");
        StringAssert.Contains(args, "-map 0:a:0");
        StringAssert.Contains(args, "-map 0:v?");
        StringAssert.Contains(args, "-c:a aac");
        StringAssert.Contains(args, "-b:a 256k");
        StringAssert.Contains(args, "-c:v copy");
        StringAssert.Contains(args, "-disposition:v attached_pic");
    }

    [TestMethod]
    public void Build_UsesCoverFriendlyArgumentsForMp3()
    {
        var options = ConversionOptions.Default with
        {
            OutputFormat = AudioOutputFormat.Mp3,
            Ffmpeg = FfmpegOptions.Default with { BitrateKbps = 320 }
        };

        var args = FfmpegArgumentBuilder.Build("input.flac", "output.mp3", options);

        StringAssert.Contains(args, "-map 0:a:0");
        StringAssert.Contains(args, "-map 0:v?");
        StringAssert.Contains(args, "-c:v copy");
        StringAssert.Contains(args, "-id3v2_version 3");
    }

    private sealed class FakeNativeNcmDump(string outputPath) : INativeNcmDump
    {
        public string Convert(string sourcePath, string outputDirectory, bool fixMetadata) => outputPath;
    }

    private sealed class FakeAudioTranscoder(string outputPath, IReadOnlyList<int>? progressSteps = null) : IAudioTranscoder
    {
        public bool WasCalled { get; private set; }

        public string Convert(string inputPath, ConversionOptions options, Action<int>? reportProgress = null)
        {
            WasCalled = true;
            if (progressSteps is not null)
            {
                foreach (var step in progressSteps)
                {
                    reportProgress?.Invoke(step);
                }
            }

            File.WriteAllText(outputPath, "transcoded");
            return outputPath;
        }
    }

    private sealed class CollectingProgress(List<ConversionItem> reports) : IProgress<ConversionItem>
    {
        public void Report(ConversionItem value) => reports.Add(value);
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
