using System.Text.RegularExpressions;

namespace Aetos.RoslynAnalyzer.Tools.Internal;

internal sealed record GitHubRepository(string Owner, string Name);

internal static partial class GitInfo
{
    [GeneratedRegex(@"^(?:https?://|git@|ssh://git@)github\.com[/:](?<owner>[^/]+)/(?<repo>[^/]+?)(?:\.git)?/?$")]
    private static partial Regex GitHubUrl { get; }

    [GeneratedRegex(@"(?<=://)[^/]*@")]
    private static partial Regex Credentials { get; }

    /// <summary>The GitHub repository a remote URL points at, or null when it points anywhere else.</summary>
    public static GitHubRepository? ParseRemote(string? url)
    {
        return GitHubUrl.Match(url ?? "") is { Success: true } m
            ? new GitHubRepository(m.Groups["owner"].Value, m.Groups["repo"].Value)
            : null;
    }

    public static ProcessResult ReadOriginUrl(string root)
    {
        return Shell.Exec("git", ["remote", "get-url", "origin"], root, 15000);
    }

    /// <summary>A remote URL without the user name and password it may contain, so that it can be reported.</summary>
    public static string WithoutCredentials(string url)
    {
        return Credentials.Replace(url, "");
    }
}
