namespace GameMic.Tests;

public sealed class AppPathsTests
{
    [Fact]
    public void ExecutableInsideAppUsesParentAsPortableRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "game-mic-test", Guid.NewGuid().ToString("N"));
        var paths = AppPaths.Resolve(Array.Empty<string>(), Path.Combine(root, "app"));

        Assert.Equal(Path.GetFullPath(root), paths.Root);
        Assert.Equal(Path.Combine(root, "audio"), paths.AudioDirectory);
    }

    [Fact]
    public void DataRootOverrideMustBeAbsolute()
    {
        Assert.Throws<ArgumentException>(() => AppPaths.Resolve(new[] { "--data-root", "relative" }, Path.GetTempPath()));
    }
}
