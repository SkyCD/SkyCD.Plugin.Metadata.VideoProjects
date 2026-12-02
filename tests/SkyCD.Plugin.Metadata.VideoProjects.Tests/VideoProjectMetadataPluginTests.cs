using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.VideoProjects.Models;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Metadata.VideoProjects.Tests;

public sealed class VideoProjectMetadataPluginTests
{
    [Fact]
    public async Task ExtractAsync_IdentifiesEverySupportedProjectFormat()
    {
        var plugin = new VideoProjectMetadataPlugin();
        foreach (var (extension, content) in VideoProjectFixtures.SupportedSources())
        {
            var result = await plugin.ExtractAsync(new MediaItem(extension, null, content.Length),
                new ByteArrayMediaSource(content), null, CancellationToken.None);

            Assert.Contains(extension, plugin.Descriptor.Extensions);
            Assert.Contains(result.Values, value => value.Key == VideoProjectSchema.Application);
        }
    }

    [Theory]
    [InlineData(25, 25)]
    [InlineData(30000.0 / 1001, 29.97)]
    public async Task ExtractAsync_VegasProjectReportsTheStoredFrameRate(double stored, double expected)
    {
        var content = VideoProjectFixtures.Vegas(frameRate: stored);
        var result = await new VideoProjectMetadataPlugin().ExtractAsync(new MediaItem(".veg", null, content.Length),
            new ByteArrayMediaSource(content), null, CancellationToken.None);

        Assert.Equal(expected, Assert.Single(result.Values, value => value.Key == VideoProjectSchema.FrameRate).Number);
    }

    [Theory]
    [InlineData(null, 136u)]
    [InlineData(25.0, 0u)]
    [InlineData(double.NaN, 136u)]
    [InlineData(double.PositiveInfinity, 136u)]
    [InlineData(-25.0, 136u)]
    public async Task ExtractAsync_VegasProjectOmitsMissingOrInvalidFrameRates(double? stored, uint layout)
    {
        var content = VideoProjectFixtures.Vegas(frameRate: stored, settingsLayout: layout);
        var result = await new VideoProjectMetadataPlugin().ExtractAsync(new MediaItem(".veg", null, content.Length),
            new ByteArrayMediaSource(content), null, CancellationToken.None);

        Assert.Contains(result.Values, value => value.Key == VideoProjectSchema.ApplicationVersion && value.Text == "8");
        Assert.DoesNotContain(result.Values, value => value.Key == VideoProjectSchema.FrameRate);
    }
}
