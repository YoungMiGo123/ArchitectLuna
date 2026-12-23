using System.Security.Cryptography;
using System.Text;

namespace ArchitectLuna.Core.Packs;

/// <summary>
/// A pack's content hash: SHA-256 over every file's path and its text with line endings made LF, in
/// path order, so the same pack hashes the same on every OS and any change to it changes the hash.
/// Written <c>sha256:&lt;hex&gt;</c>.
/// </summary>
public static class PackHash
{
    public static string Normalise(string text) => text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    public static string Compute(IReadOnlyDictionary<string, string> files)
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var (path, text) in files.OrderBy(f => f.Key, StringComparer.Ordinal))
        {
            sha.AppendData(Encoding.UTF8.GetBytes(path));
            sha.AppendData(new byte[] { 0 });
            sha.AppendData(Encoding.UTF8.GetBytes(Normalise(text)));
            sha.AppendData(new byte[] { 0 });
        }

        return "sha256:" + Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
    }

    /// <summary>The SHA-256 of a file's bytes as lower-case hex (what <c>sha256sum</c> prints).</summary>
    public static string OfBytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    /// <summary>A short form for messages: the first 12 hex digits.</summary>
    public static string Short(string hash)
    {
        var hex = hash.StartsWith("sha256:", StringComparison.Ordinal) ? hash[7..] : hash;
        return hex.Length > 12 ? hex[..12] : hex;
    }
}

/// <summary>Files a pack must never hold: anything that could run on a developer's machine.</summary>
public static class PackFiles
{
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".dll", ".so", ".dylib", ".bin", ".com", ".msi", ".msix", ".app", ".jar", ".class", ".wasm",
        ".sh", ".bash", ".zsh", ".fish", ".ps1", ".psm1", ".psd1", ".bat", ".cmd", ".vbs", ".vbe", ".wsf", ".js", ".mjs", ".cjs",
        ".py", ".pyc", ".rb", ".pl", ".php", ".lua", ".csx", ".fsx", ".scr", ".pif", ".lnk", ".reg", ".nupkg",
        ".targets", ".props",
    };

    /// <summary>
    /// True for executables, scripts and MSBuild files that a build would import. Templates
    /// (<c>.sbn</c>), YAML, JSON, Markdown and text are fine; so is a <c>.cs.sbn</c> template, which is
    /// text until a template renders it into the solution.
    /// </summary>
    public static bool IsExecutable(string relativePath) =>
        ExecutableExtensions.Contains(Path.GetExtension(relativePath));
}
