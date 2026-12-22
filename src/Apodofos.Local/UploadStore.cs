// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

namespace Apodofos.Local;

/// <summary>
/// The copies of the reports that the browser page sends. Each running shell has its own folder under <c>uploads</c>, held by
/// a lock file, and deletes it when it stops. What a killed shell or a version before 1.3.2 left behind is deleted at the next
/// start; the folder of a shell that is still running is left alone. Deleting never throws.
/// </summary>
public sealed class UploadStore : IDisposable
{
    private const string LockName = ".lock";
    private static readonly TimeSpan UnlockedGrace = TimeSpan.FromMinutes(1);

    private readonly string _own;
    private readonly object _gate = new();
    private FileStream? _lock;
    private bool _disposed;

    public UploadStore(string dataDirectory)
    {
        Root = Path.Combine(dataDirectory, "uploads");
        _own = Path.Combine(Root, Guid.NewGuid().ToString("N"));
        RemoveLeftovers();
    }

    public string Root { get; }

    /// <summary>Path for a new copy; creates the folder of this shell on first use, readable by the current user only.</summary>
    public string NewFile(string safeName)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_lock == null)
            {
                if (OperatingSystem.IsWindows()) Directory.CreateDirectory(_own);
                else Directory.CreateDirectory(_own, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                _lock = new FileStream(Path.Combine(_own, LockName), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            }
        }
        return Path.Combine(_own, Guid.NewGuid().ToString("N")[..8] + "-" + safeName);
    }

    public bool Contains(string path) =>
        path.StartsWith(Root + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _lock?.Dispose();
            _lock = null;
            Try(() => { if (Directory.Exists(_own)) Directory.Delete(_own, recursive: true); });
            RemoveRootWhenEmpty();
        }
    }

    private void RemoveLeftovers()
    {
        if (!Directory.Exists(Root)) return;
        Try(() =>
        {
            foreach (var file in Directory.GetFiles(Root)) Try(() => File.Delete(file)); // versions before 1.3.2 wrote here
            foreach (var folder in Directory.GetDirectories(Root))
                if (!InUse(folder)) Try(() => Directory.Delete(folder, recursive: true));
        });
        RemoveRootWhenEmpty();
    }

    private static bool InUse(string folder)
    {
        var lockFile = Path.Combine(folder, LockName);
        // another shell may be between creating its folder and its lock file
        if (!File.Exists(lockFile)) return DateTime.UtcNow - Directory.GetLastWriteTimeUtc(folder) < UnlockedGrace;
        try
        {
            using var probe = new FileStream(lockFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return true; }
    }

    private void RemoveRootWhenEmpty() =>
        Try(() => { if (Directory.Exists(Root) && !Directory.EnumerateFileSystemEntries(Root).Any()) Directory.Delete(Root); });

    private static void Try(Action action)
    {
        try { action(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* the next start tries again */ }
    }
}
