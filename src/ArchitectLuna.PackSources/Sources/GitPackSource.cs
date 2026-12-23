using System.Diagnostics;
using System.Net;
using System.Text.RegularExpressions;

namespace ArchitectLuna.PackSources.Sources;

/// <summary>
/// A pack in a git repository: <c>git+https://host/org/repo.git</c> (also <c>git+ssh://</c>,
/// <c>git+file://</c>, and <c>git+http://</c> on this machine), with <c>ref</c> (a tag, branch or full
/// commit; default the repository's default branch) and <c>path</c> (the pack's folder in the repo).
/// The ref is resolved to a commit, which the lock records; later runs use that exact commit, from the
/// cache when it is there (offline too), until <c>packs update</c>. The git command line does the
/// fetching, so the person's own git sign-in (credential helpers, SSH keys) is used and never stored.
/// </summary>
public sealed partial class GitPackSource : IPackSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    public string Name => "git";

    public IReadOnlyCollection<string> Settings { get; } = new[] { "ref" };

    public bool Handles(string source) => PackSourceRegistry.SchemeOf(source) is { } scheme && scheme.StartsWith("git+", StringComparison.Ordinal);

    public PackFetch Fetch(PackSourceRequest request, CancellationToken cancellationToken)
    {
        var url = request.Source["git+".Length..];
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
            || !(uri.Scheme is "https" or "ssh" or "file" || (uri.Scheme == "http" && IsLoopback(uri))))
        {
            return new PackFetch.Failed("a git source is git+https://, git+ssh:// or git+file:// (git+http:// only for localhost, for testing).");
        }

        var path = string.IsNullOrWhiteSpace(request.Path) ? null : request.Path.Trim().Replace('\\', '/').Trim('/');
        var cache = PackCache.For(Name, url);
        var trees = Path.Combine(cache, "trees", PackCacheKey(path ?? "."));

        // The lock's commit (or a full commit as the ref) already unpacked: use it, offline.
        var pinned = request.Locked?.Resolved is { } locked && IsCommit(locked) ? locked
            : request.Ref is { } refValue && IsCommit(refValue) ? refValue.ToLowerInvariant()
            : null;
        if (pinned is not null && PackCache.Cached(trees, pinned) is { } cachedTree)
        {
            return new PackFetch.Directory(cachedTree, PathApplied: true) { Resolved = pinned };
        }

        var repo = Path.Combine(cache, "repo.git");
        if (!Directory.Exists(repo))
        {
            Directory.CreateDirectory(cache);
            var staging = repo + ".tmp-" + Guid.NewGuid().ToString("N")[..8];
            if (Git(null, cancellationToken, "init", "--bare", "--quiet", staging) is { Error: { } initError })
            {
                PackCache.TryDelete(staging);
                return new PackFetch.Failed(initError);
            }

            try
            {
                Directory.Move(staging, repo);
            }
            catch (IOException)
            {
                PackCache.TryDelete(staging);
            }
        }

        var target = pinned ?? request.Ref ?? "HEAD";
        var fetched = Git(repo, cancellationToken, "fetch", "--quiet", "--no-tags", "--depth", "1", url, target);
        if (fetched.Error is not null && pinned is not null)
        {
            // Some servers won't hand out a commit by its id: fetch every branch and tag, then look for it.
            fetched = Git(repo, cancellationToken, "fetch", "--quiet", "--force", url, "+refs/heads/*:refs/luna/heads/*", "+refs/tags/*:refs/luna/tags/*");
            if (fetched.Error is null && Git(repo, cancellationToken, "cat-file", "-e", pinned + "^{commit}").Error is not null)
            {
                return new PackFetch.Failed($"the repository has no commit {pinned}. If the pin is wrong, run 'architect-luna packs update'.");
            }
        }

        if (fetched.Error is { } fetchError)
        {
            return new PackFetch.Failed($"could not be fetched with git: {fetchError} Git uses your own sign-in for this host (a credential helper, an SSH key, or a token in its url insteadOf setting); the spec never holds one.");
        }

        var commit = pinned ?? Git(repo, cancellationToken, "rev-parse", "FETCH_HEAD^{commit}").Output?.Trim();
        if (commit is null || !IsCommit(commit))
        {
            return new PackFetch.Failed($"git could not resolve '{target}' to a commit.");
        }

        if (PackCache.Cached(trees, commit) is { } tree)
        {
            return new PackFetch.Directory(tree, PathApplied: true) { Resolved = commit };
        }

        var archiveArgs = path is null
            ? new[] { "archive", "--format=tar", commit }
            : new[] { "archive", "--format=tar", commit, "--", path };
        var archive = GitBytes(repo, cancellationToken, archiveArgs);
        if (archive.Error is { } archiveError)
        {
            return new PackFetch.Failed(path is null ? $"git could not read commit {commit}: {archiveError}" : $"commit {commit} has no folder '{path}' ({archiveError})");
        }

        var (folder, errors) = PackCache.Store(trees, commit, archive.Bytes!, path);
        return folder is null ? new PackFetch.Failed(errors) : new PackFetch.Directory(folder, PathApplied: true) { Resolved = commit };
    }

    private static string PackCacheKey(string path) => ArchitectLuna.Core.Packs.PackHash.OfBytes(System.Text.Encoding.UTF8.GetBytes(path))[..16];

    private static bool IsCommit(string value) => CommitPattern().IsMatch(value);

    private static bool IsLoopback(Uri uri) =>
        uri.IsLoopback || (IPAddress.TryParse(uri.Host.Trim('[', ']'), out var address) && IPAddress.IsLoopback(address));

    private static (string? Output, string? Error) Git(string? directory, CancellationToken cancellationToken, params string[] args)
    {
        var (bytes, error) = GitBytes(directory, cancellationToken, args);
        return (bytes is null ? null : System.Text.Encoding.UTF8.GetString(bytes), error);
    }

    /// <summary>Runs git with no prompts and no external transports; stdout as bytes, or the error git printed.</summary>
    private static (byte[]? Bytes, string? Error) GitBytes(string? directory, CancellationToken cancellationToken, params string[] args)
    {
        var start = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };

        // ext:: transports could run a command: never. Never prompt: a missing sign-in is an error, not a hang.
        foreach (var arg in new[] { "-c", "protocol.ext.allow=never", "-c", "core.hooksPath=" + (OperatingSystem.IsWindows() ? "NUL" : "/dev/null") })
        {
            start.ArgumentList.Add(arg);
        }

        if (directory is not null)
        {
            start.ArgumentList.Add("--git-dir");
            start.ArgumentList.Add(directory);
        }

        foreach (var arg in args)
        {
            start.ArgumentList.Add(arg);
        }

        start.Environment["GIT_TERMINAL_PROMPT"] = "0";
        start.Environment["GCM_INTERACTIVE"] = "never";
        start.Environment["GIT_SSH_COMMAND"] = Environment.GetEnvironmentVariable("GIT_SSH_COMMAND") ?? "ssh -o BatchMode=yes";

        Process process;
        try
        {
            process = Process.Start(start) ?? throw new InvalidOperationException("git did not start.");
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return (null, $"git is needed for git pack sources and could not be started ({ex.Message}). Install git and try again.");
        }

        using (process)
        {
            var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
            using var output = new MemoryStream();
            var copy = process.StandardOutput.BaseStream.CopyToAsync(output, cancellationToken);
            if (!process.WaitForExit(Timeout))
            {
                process.Kill(entireProcessTree: true);
                return (null, $"git took longer than {Timeout.TotalMinutes} minutes and was stopped.");
            }

            copy.GetAwaiter().GetResult();
            var error = stderr.GetAwaiter().GetResult().Trim();
            if (process.ExitCode != 0)
            {
                return (null, string.IsNullOrEmpty(error) ? $"git exited with {process.ExitCode}." : LastLines(error));
            }

            return output.Length > Download.MaxBytes * 4
                ? (null, "the folder is too big for a pack.")
                : (output.ToArray(), null);
        }
    }

    private static string LastLines(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(" ", lines.TakeLast(3));
    }

    [GeneratedRegex("^[0-9a-fA-F]{40}$")]
    private static partial Regex CommitPattern();
}
