using Audio2Mic.Services;

namespace Audio2Mic.Tests;

public sealed class CoreTests
{
    [Theory]
    [InlineData(0, -1, 3, 2)]
    [InlineData(2, 1, 3, 0)]
    [InlineData(0, 1, 0, -1)]
    public void SelectionWraps(int current, int delta, int count, int expected)
    {
        Assert.Equal(expected, SelectionNavigator.Wrap(current, delta, count));
    }

    [Fact]
    public void VolumeConversionUsesDecibelsAndClamps()
    {
        Assert.Equal(1F, VolumeMath.DbToLinear(0F), 3);
        Assert.Equal(0.1F, VolumeMath.DbToLinear(-20F), 3);
        Assert.Equal(VolumeMath.MinimumDb, VolumeMath.SliderToDb(-1000));
    }

    [Fact]
    public void SpokenNameContainsFilenameOnly()
    {
        Assert.Equal("开场 音效 01", FileNameSpeech.FromDisplayName("开场_音效-01"));
    }

    [Fact]
    public void VoiceMeeterRoutingTouchesOnlyRequiredStripsAndB1()
    {
        var commands = VoiceMeeterRouting.Build("麦克风 (Generic USB Audio)");

        Assert.Equal(3, commands.Count);
        Assert.Contains(commands, item => item.Name == "Strip[0].Device.WDM" && item.StringValue == "Generic USB Audio");
        Assert.Contains(commands, item => item.Name == "Strip[0].B1" && item.FloatValue == 1F);
        Assert.Contains(commands, item => item.Name == "Strip[3].B1" && item.FloatValue == 1F);
        Assert.All(commands, item => Assert.True(
            item.Name.StartsWith("Strip[0].", StringComparison.Ordinal) ||
            item.Name.StartsWith("Strip[3].", StringComparison.Ordinal)));
        Assert.DoesNotContain(commands, item => item.Name.Contains(".A1", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(commands, item => item.Name.StartsWith("Bus[", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(commands, item => item.Name.StartsWith("Option.", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(commands, item => item.Name.StartsWith("Command.", StringComparison.OrdinalIgnoreCase));
    }
}
