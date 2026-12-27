using System;

namespace Aetos.RoslynAnalyzer.Tools.Internal;

internal sealed record GitHubRepository(string Owner, string Name);

internal static class GitInfo
{
    /// <summary>Git's short form of an SSH remote, which has no scheme and is not a URI.</summary>
    private const string GitHubSshPrefix = "git@github.com:";

    /// <summary>The GitHub repository a remote URL points at, or null when it points anywhere else.</summary>
    public static GitHubRepository? ParseRemote(string? url)
    {
        string path;
        if (url?.StartsWith(GitHubSshPrefix, StringComparison.OrdinalIgnoreCase) == true)
        {
            path = url[GitHubSshPrefix.Length..];
        }
        else if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri is { Scheme: "https" or "http" or "ssh", Host: "github.com" })
        {
            path = uri.AbsolutePath;
        }
        else
        {
            return null;
        }

        if (path.Trim('/').Split('/') is not [{ Length: > 0 } owner, var name])
        {
            return null;
        }

        name = name.EndsWith(".git", StringComparison.Ordinal) ? name[..^".git".Length] : name;
        return name.Length > 0 ? new GitHubRepository(owner, name) : null;
    }

    public static ProcessResult ReadOriginUrl(string root)
    {
        return Shell.Exec("git", ["remote", "get-url", "origin"], root, 15000);
    }

    /// <summary>A remote URL without the user name and password it may contain, so that it can be reported.</summary>
    public static string WithoutCredentials(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return url[(url.LastIndexOf('@', StringComparison.Ordinal) + 1)..];
        }

        return uri.UserInfo.Length > 0
            ? uri.GetComponents(UriComponents.AbsoluteUri & ~UriComponents.UserInfo, UriFormat.UriEscaped)
            : url;
    }
}
