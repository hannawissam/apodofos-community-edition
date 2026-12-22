// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Wissam HANNA

using Apodofos.Local;

namespace Apodofos.Tests;

/// <summary>The browser shell keeps a copy of a report only while it runs.</summary>
public sealed class UploadStoreTests : IDisposable
{
    private readonly string _data = Directory.CreateTempSubdirectory("apodofos-uploads-").FullName;
    private string Root => Path.Combine(_data, "uploads");

    public void Dispose() => Directory.Delete(_data, recursive: true);

    [Fact]
    public void Copies_are_deleted_when_the_shell_stops()
    {
        string path;
        using (var store = new UploadStore(_data))
        {
            path = store.NewFile("awr.html");
            File.WriteAllText(path, "report");
            Assert.True(store.Contains(path));
            Assert.False(store.Contains(Path.Combine(_data, "recent.json")));
        }
        Assert.False(File.Exists(path));
        Assert.False(Directory.Exists(Root));
    }

    [Fact]
    public void Copies_of_a_killed_shell_and_of_older_versions_are_deleted_at_the_next_start()
    {
        var killed = Directory.CreateDirectory(Path.Combine(Root, "killed")).FullName;
        File.WriteAllText(Path.Combine(killed, ".lock"), "");
        File.WriteAllText(Path.Combine(killed, "a.html"), "report");
        File.WriteAllText(Path.Combine(Root, "0123-old.html"), "report");
        File.WriteAllText(Path.Combine(_data, "recent.json"), "[]");

        using var store = new UploadStore(_data);

        Assert.False(Directory.Exists(Root));
        Assert.True(File.Exists(Path.Combine(_data, "recent.json")));
    }

    [Fact]
    public void Copies_of_a_shell_that_still_runs_are_kept()
    {
        using var first = new UploadStore(_data);
        var path = first.NewFile("awr.html");
        File.WriteAllText(path, "report");

        new UploadStore(_data).Dispose();

        Assert.True(File.Exists(path));
    }
}
