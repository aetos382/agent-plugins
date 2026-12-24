using System.Text.RegularExpressions;

namespace Aetos.RoslynAnalyzer.Tools.Internal;

internal sealed record GitHubRepository(string Owner, string Name);

internal static partial class GitInfo
{
    private const string OriginPrefix = "origin/";

    [GeneratedRegex(@"^(?:https?://|git@|ssh://git@)github\.com[/:](?<owner>[^/]+)/(?<repo>[^/]+?)(?:\.git)?/?$")]
    private static partial Regex GitHubUrl { get; }

    /// <summary>The GitHub repository a remote URL points at, or null when it points anywhere else.</summary>
    public static GitHubRepository? ParseRemote(string? url)
    {
        return GitHubUrl.Match(url ?? "") is { Success: true } m
            ? new GitHubRepository(m.Groups["owner"].Value, m.Groups["repo"].Value)
            : null;
    }

    public static GitHubRepository? ReadOrigin(string root)
    {
        return ParseRemote(Shell.Exec("git", ["remote", "get-url", "origin"], root, 15000).Output);
    }

    /// <summary>
    /// The default branch of origin, null when neither the clone nor gh knows it. The checked out branch is not a
    /// fallback, because a help link built from it dies with the branch.
    /// </summary>
    public static string? ReadDefaultBranch(string root)
    {
        if (Shell.Exec("git", ["symbolic-ref", "--short", "refs/remotes/origin/HEAD"], root, 15000).Output is { Length: > 0 } head)
        {
            return head.StartsWith(OriginPrefix, System.StringComparison.Ordinal) ? head[OriginPrefix.Length..] : head;
        }

        var branch = Shell.Exec("gh", ["repo", "view", "--json", "defaultBranchRef", "-q", ".defaultBranchRef.name"], root, 15000).Output;
        return string.IsNullOrEmpty(branch) ? null : branch;
    }
}
