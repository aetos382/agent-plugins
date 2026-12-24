using Aetos.RoslynAnalyzer.Tools.Internal;

namespace Aetos.RoslynAnalyzer.Tools.Tests;

/// <summary>
/// Reading the origin URL. What comes out of here is baked into every new descriptor's helpLinkUri, and a wrong
/// URL is only noticed by whoever clicks it after the release.
/// </summary>
[TestClass]
public sealed class GitInfoTests
{
    /// <summary>
    /// Guarantees the URL shapes git actually stores are all read into the same two parts, since which one a
    /// clone has depends on how it was cloned and not on anything the repository chose.
    /// </summary>
    [TestMethod]
    [DataRow("https://github.com/aetos382/roslyn-skills.git")]
    [DataRow("https://github.com/aetos382/roslyn-skills")]
    [DataRow("git@github.com:aetos382/roslyn-skills.git")]
    [DataRow("ssh://git@github.com/aetos382/roslyn-skills.git")]
    [DataRow("http://github.com/aetos382/roslyn-skills/")]
    public void EveryUrlShapeGitStoresIsRead(string remote)
    {
        var repository = GitInfo.ParseRemote(remote);

        Assert.IsNotNull(repository);
        Assert.AreEqual("aetos382", repository.Owner);
        Assert.AreEqual("roslyn-skills", repository.Name);
    }

    /// <summary>
    /// Guarantees a URL that does not name a repository on github.com yields nothing, since the help link has the
    /// layout of GitHub's URLs and would be broken anywhere else.
    /// </summary>
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("/srv/git/analyzers.git")]
    [DataRow(@"C:\repos\analyzers")]
    [DataRow("https://github.com/aetos382")]
    [DataRow("https://gitlab.com/contoso/analyzers.git")]
    [DataRow("https://github.com.example.com/contoso/analyzers.git")]
    public void AUrlThatIsNotAGitHubRepositoryYieldsNothing(string? remote)
    {
        Assert.IsNull(GitInfo.ParseRemote(remote));
    }
}
