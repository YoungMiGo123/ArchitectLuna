using ArchitectLuna.Core.Packs;

namespace ArchitectLuna.PackSources;

/// <summary>Reads a download into memory, refusing anything bigger than a pack can be.</summary>
public static class Download
{
    /// <summary>Largest download accepted: a pack is templates and settings (a NuGet package adds a little).</summary>
    public const long MaxBytes = PackLoader.MaxBytes + (1024 * 1024);

    public static string TooBig => $"the file is larger than {MaxBytes / 1024 / 1024} MB, too big for a pack.";

    /// <summary>The stream's bytes, or null when it is too big.</summary>
    public static byte[]? Read(Stream stream)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxBytes)
            {
                return null;
            }
        }

        return buffer.ToArray();
    }
}
