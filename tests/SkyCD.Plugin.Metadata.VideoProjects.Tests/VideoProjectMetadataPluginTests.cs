using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.VideoProjects.Models;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.TestSupport;
using Xunit;
using SkyCD.SDK.Properties;

namespace SkyCD.Plugin.Metadata.VideoProjects.Tests;

public sealed class VideoProjectMetadataPluginTests
{
    [Fact]
    public async Task ExtractAsync_IdentifiesEverySupportedProjectFormat()
    {
        var plugin = new VideoProjectMetadataPlugin(new RecordingTranslationRegistry());
        foreach (var (extension, content) in VideoProjectFixtures.SupportedSources())
        {
            var result = await GatherAsync(plugin, extension, content);

            Assert.Contains(extension, plugin.SupportedExtensions);
            Assert.Contains(VideoProjectSchema.Application, result.Keys);
        }
    }

    [Theory]
    [InlineData(25, 25)]
    [InlineData(30000.0 / 1001, 29.97)]
    public async Task ExtractAsync_VegasProjectReportsTheStoredFrameRate(double stored, double expected)
    {
        var content = VideoProjectFixtures.Vegas(frameRate: stored);
        var result = await GatherAsync(new VideoProjectMetadataPlugin(new RecordingTranslationRegistry()), ".veg", content);

        Assert.Equal(expected, Assert.IsType<double>(result[KnownPropertyKeys.FrameRate]));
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
        var result = await GatherAsync(new VideoProjectMetadataPlugin(new RecordingTranslationRegistry()), ".veg", content);

        Assert.Equal("8", result[VideoProjectSchema.ApplicationVersion]);
        Assert.DoesNotContain(KnownPropertyKeys.FrameRate, result.Keys);
    }

    private static async Task<Dictionary<string, object>> GatherAsync(VideoProjectMetadataPlugin gatherer,
        string extension, byte[] content)
    {
        using var source = new ByteArrayMetadataStream(content);
        using var input = new MetadataGatheringInput("fixture" + extension, source);
        var properties = new Dictionary<string, object>();
        await gatherer.GatherAsync(MetadataTarget.FilePath("fixture" + extension), properties, input, CancellationToken.None);
        return properties;
    }

}
