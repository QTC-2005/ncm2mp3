using System.Runtime.InteropServices;
using System.Text;

namespace Ncm2Mp3.Core;

public interface INativeNcmDump
{
    string Convert(string sourcePath, string outputDirectory, bool fixMetadata);
}

public sealed class NativeNcmDump : INativeNcmDump
{
    private const string DllName = "libncmdump.dll";

    public string Convert(string sourcePath, string outputDirectory, bool fixMetadata)
    {
        var source = Utf8String.Alloc(sourcePath);
        var output = Utf8String.Alloc(outputDirectory);
        IntPtr handle = IntPtr.Zero;

        try
        {
            handle = CreateNeteaseCrypt(source.Pointer);
            if (handle == IntPtr.Zero)
            {
                throw new InvalidOperationException("Cannot create ncmdump converter.");
            }

            var result = Dump(handle, output.Pointer);
            if (result != 0)
            {
                throw new InvalidOperationException("ncmdump failed to dump audio data.");
            }

            if (fixMetadata)
            {
                FixMetadata(handle);
            }

            return DetectOutputPath(sourcePath, outputDirectory);
        }
        finally
        {
            if (handle != IntPtr.Zero)
            {
                DestroyNeteaseCrypt(handle);
            }

            source.Dispose();
            output.Dispose();
        }
    }

    private static string DetectOutputPath(string sourcePath, string outputDirectory)
    {
        var stem = Path.GetFileNameWithoutExtension(sourcePath);
        var mp3 = Path.Combine(outputDirectory, stem + ".mp3");
        if (File.Exists(mp3))
        {
            return mp3;
        }

        var flac = Path.Combine(outputDirectory, stem + ".flac");
        if (File.Exists(flac))
        {
            return flac;
        }

        throw new InvalidOperationException("ncmdump completed but no output file was found.");
    }

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr CreateNeteaseCrypt(IntPtr path);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern int Dump(IntPtr neteaseCrypt, IntPtr outputPath);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void FixMetadata(IntPtr neteaseCrypt);

    [DllImport(DllName, CallingConvention = CallingConvention.Cdecl)]
    private static extern void DestroyNeteaseCrypt(IntPtr neteaseCrypt);

    private sealed class Utf8String : IDisposable
    {
        public IntPtr Pointer { get; private set; }

        private Utf8String(IntPtr pointer)
        {
            Pointer = pointer;
        }

        public static Utf8String Alloc(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            var pointer = Marshal.AllocHGlobal(bytes.Length + 1);
            Marshal.Copy(bytes, 0, pointer, bytes.Length);
            Marshal.WriteByte(pointer, bytes.Length, 0);
            return new Utf8String(pointer);
        }

        public void Dispose()
        {
            if (Pointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(Pointer);
                Pointer = IntPtr.Zero;
            }
        }
    }
}
