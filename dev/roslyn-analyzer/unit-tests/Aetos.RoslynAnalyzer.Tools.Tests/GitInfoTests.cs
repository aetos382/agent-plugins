using Aetos.RoslynAnalyzer.Tools.Internal;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>
/// Reading the origin URL. What comes out of here is baked into every new descriptor's helpLinkUri, and a wrong
/// URL is only noticed by whoever clicks it after the release.
/// </summary>
[TestClass]
public sealed class GitInfoTests
{
    /// <summary>Which form a clone has depends on how it was cloned, not on anything the repository chose.</summary>
    [TestMethod]
    [DataRow("https://github.com/aetos382/roslyn-skills.git")]
    [DataRow("https://github.com/aetos382/roslyn-skills")]
    [DataRow("git@github.com:aetos382/roslyn-skills.git")]
    [DataRow("ssh://git@github.com/aetos382/roslyn-skills.git")]
    [DataRow("http://github.com/aetos382/roslyn-skills/")]
    [DataRow("https://alice@github.com/aetos382/roslyn-skills.git")]
    [DataRow("https://alice:token@github.com/aetos382/roslyn-skills.git")]
    [DataRow("https://GitHub.com/aetos382/roslyn-skills")]
    [DataRow("https://github.com:443/aetos382/roslyn-skills")]
    [DataRow("ssh://git@github.com:22/aetos382/roslyn-skills.git")]
    public void GitHubのリポジトリのURLを読むと_書き方によらず所有者と名前を返す(string remote)
    {
        var repository = GitInfo.ParseRemote(remote);

        Assert.IsNotNull(repository);
        Assert.AreEqual("aetos382", repository.Owner);
        Assert.AreEqual("roslyn-skills", repository.Name);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("/srv/git/analyzers.git")]
    [DataRow(@"C:\repos\analyzers")]
    [DataRow("https://github.com/aetos382")]
    [DataRow("https://gitlab.com/contoso/analyzers.git")]
    [DataRow("https://github.com.example.com/contoso/analyzers.git")]
    [DataRow("https://github.com:token@example.com/analyzers")]
    [DataRow("https://github.com@example.com/contoso/analyzers")]
    public void GitHubのリポジトリでないURLを読むと_何も返さない(string? remote)
    {
        Assert.IsNull(GitInfo.ParseRemote(remote));
    }
}
