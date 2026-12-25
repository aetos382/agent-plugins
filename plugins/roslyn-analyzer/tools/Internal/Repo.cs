using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Aetos.RoslynAnalyzer.Tools.Internal;

/// <summary>The repository root, or the reason none was found: exactly one of the two is null.</summary>
internal sealed record RepoRoot(string? Path, string? Error);

internal static partial class Repo
{
    /// <summary>
    /// The repository root: git's answer, else the nearest ancestor holding a .git entry, else none, with git's
    /// reason for not answering. A path that does not exist is never taken for a part of a repository above it.
    /// </summary>
    public static RepoRoot GetRoot(string start)
    {
        if (!Directory.Exists(start))
        {
            return new RepoRoot(null, "the directory does not exist");
        }

        var full = Path.GetFullPath(start);
        var git = Shell.Exec("git", ["rev-parse", "--show-toplevel"], full, 15000);
        if (git.Output is { Length: > 0 } top)
        {
            return new RepoRoot(Path.GetFullPath(top), null);
        }

        for (var dir = full; dir is not null; dir = Path.GetDirectoryName(dir))
        {
            if (HasGitEntry(dir))
            {
                return new RepoRoot(dir, null);
            }
        }

        return new RepoRoot(null, git.Error);
    }

    /// <summary>
    /// Whether a directory is the root of a working tree. A worktree and a submodule carry a .git file rather
    /// than a directory.
    /// </summary>
    public static bool HasGitEntry(string directory)
    {
        return Path.Exists(Path.Combine(directory, ".git"));
    }

    public static string Rel(string root, string full)
    {
        return Path.GetRelativePath(root, full).Replace('\\', '/');
    }

    [GeneratedRegex(@"(^|[\\/])(bin|obj|\.git|\.vs|node_modules|artifacts|TestResults)([\\/]|$)")]
    private static partial Regex BuildOutput { get; }

    /// <summary>
    /// Whether a path is inside a directory that holds build output or tooling state. It takes a path relative to
    /// the repository root, because the names above the root say nothing about the repository: one checked out
    /// under a directory called artifacts is not build output.
    /// </summary>
    public static bool IsBuildOutput(string relativePath)
    {
        return BuildOutput.IsMatch(relativePath);
    }
}

/// <summary>
/// One walk of one repository: the root, the plugin trees left out of it, and the directories that could not
/// be read. State lives on the instance rather than in statics so a scan cannot leak its exclusions into the
/// next one, and so a test never has to reset the production copy.
/// </summary>
internal sealed class RepoScan
{
    private readonly List<string> _vendoredPlugins = [];

    public RepoScan(string root)
    {
        this.Root = Path.GetFullPath(root);

        // Empty until the search below finishes, which is what makes the search see the whole tree.
        this._vendoredPlugins.AddRange(this.FindVendoredPlugins());
    }

    public string Root { get; }

    /// <summary>
    /// Directory trees belonging to a Claude Code plugin checked into the repository. Their sample files look
    /// exactly like the real thing — this plugin's own examples/DiagnosticIds.cs declares a full set of IDs —
    /// so scanning them would report the plugin's samples as the repository's conventions. Detected by a
    /// plugin manifest, a SKILL.md, or a .claude/plugins directory.
    /// </summary>
    public IReadOnlyList<string> VendoredPlugins => this._vendoredPlugins;

    public bool IsExcluded(string path)
    {
        return Repo.IsBuildOutput(this.Rel(path)) || this.IsInVendoredPlugin(path);
    }

    public IEnumerable<string> Files(string directory, string pattern)
    {
        foreach (var dir in this.Directories(directory))
        {
            foreach (var file in Directory.GetFiles(dir, pattern))
            {
                yield return file;
            }
        }
    }

    public string Rel(string full)
    {
        return Repo.Rel(this.Root, full);
    }

    private bool IsInVendoredPlugin(string path)
    {
        return this._vendoredPlugins.Any(p =>
            path.Equals(p, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(p + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Walks the tree a directory at a time, without entering the excluded directories, nor the worktrees and
    /// submodules below the root.
    /// </summary>
    public IEnumerable<string> Directories(string start)
    {
        var pending = new Stack<string>();
        pending.Push(Path.GetFullPath(start));

        while (pending.Count > 0)
        {
            var dir = pending.Pop();
            yield return dir;

            foreach (var child in Directory.GetDirectories(dir))
            {
                if (!this.IsExcluded(child) && !Repo.HasGitEntry(child))
                {
                    pending.Push(child);
                }
            }
        }
    }

    private List<string> FindVendoredPlugins()
    {
        var found = new List<string>();
        void AddIfInside(string? dir)
        {
            if (dir is null)
            {
                return;
            }

            var full = Path.GetFullPath(dir);
            if (full.Length > this.Root.Length && !found.Contains(full, StringComparer.OrdinalIgnoreCase))
            {
                found.Add(full);
            }
        }

        foreach (var dir in this.Directories(this.Root))
        {
            if (File.Exists(Path.Combine(dir, ".claude-plugin", "plugin.json")) ||
                File.Exists(Path.Combine(dir, "SKILL.md")))
            {
                AddIfInside(dir);
            }

            if (Path.GetFileName(dir).Equals("plugins", StringComparison.OrdinalIgnoreCase) &&
                Path.GetFileName(Path.GetDirectoryName(dir) ?? "").Equals(".claude", StringComparison.OrdinalIgnoreCase))
            {
                AddIfInside(dir);
            }
        }

        // Keep only the outermost tree of each nest, so the report names one directory per plugin.
        return found.Where(f => !found.Any(o => !ReferenceEquals(o, f) && f.Length > o.Length
            && f.StartsWith(o + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))).ToList();
    }
}
