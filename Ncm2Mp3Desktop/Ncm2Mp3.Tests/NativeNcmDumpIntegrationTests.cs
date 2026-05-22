using Ncm2Mp3.Core;

namespace Ncm2Mp3.Tests;

[TestClass]
public sealed class NativeNcmDumpIntegrationTests
{
    [TestMethod]
    public void Convert_CreatesAudioFileFromBundledSample()
    {
        var sample = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "ncmdump-1.5.1", "test", "test.ncm"));
        Assert.IsTrue(File.Exists(sample), "Bundled ncmdump test.ncm is missing.");

        using var temp = new TempFolder();
        var input = Path.Combine(temp.Path, "sample.ncm");
        File.Copy(sample, input);

        var native = new NativeNcmDump();
        native.Convert(input, temp.Path, fixMetadata: true);

        var output = ConversionRunner.FindExistingOutput(input, temp.Path, AudioOutputFormat.Original);
        Assert.IsNotNull(output);
        Assert.IsTrue(File.Exists(output));
        Assert.IsGreaterThan(0, new FileInfo(output).Length);
    }

    private sealed class TempFolder : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));

        public TempFolder()
        {
            Directory.CreateDirectory(Path);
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
