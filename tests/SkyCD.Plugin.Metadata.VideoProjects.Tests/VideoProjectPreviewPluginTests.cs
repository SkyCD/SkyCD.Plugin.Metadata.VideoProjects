using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.VideoProjects.Export;
using SkyCD.Plugin.Metadata.VideoProjects.Models;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.SDK.Properties;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Plugin.Metadata.VideoProjects.Tests;

public sealed class VideoProjectPreviewPluginTests
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void Descriptor_ClaimsTheSameSourcesAsMetadata()
    {
        var preview = new VideoProjectPreviewPlugin();
        var metadata = new VideoProjectMetadataPlugin(new RecordingTranslationService());

        Assert.Equal(metadata.SupportedExtensions, preview.SupportedExtensions);
        Assert.True(preview.GatheringPriority > metadata.GatheringPriority);
        Assert.False(preview.IsOptIn);
        Assert.IsAssignableFrom<IMetadataGatherer>(preview);
    }

    [Fact]
    public async Task Preview_RendersAPngPageForEverySupportedProjectFormat()
    {
        var options = new VideoProjectPluginOptions(maxThumbnailDimension: 256);
        foreach (var (extension, content) in VideoProjectFixtures.SupportedSources())
        {
            var result = await GatherAsync(new VideoProjectPreviewPlugin(options), extension, content);

            var png = Assert.IsType<byte[]>(result[KnownPropertyKeys.Thumbnail]);
            Assert.True(png.Length > 8);
            Assert.Equal(PngSignature, png.Take(8).ToArray());
        }
    }

    [Fact]
    public async Task Preview_IsDeterministicAndOmittedWhenTheRasterizerIsUnavailable()
    {
        var content = VideoProjectFixtures.Premiere(compressed: true);
        var options = new VideoProjectPluginOptions(maxThumbnailDimension: 256);
        var first = await GatherAsync(new VideoProjectPreviewPlugin(options), ".prproj", content);
        var second = await GatherAsync(new VideoProjectPreviewPlugin(options), ".prproj", content);
        var firstPng = Assert.IsType<byte[]>(first[KnownPropertyKeys.Thumbnail]);
        var secondPng = Assert.IsType<byte[]>(second[KnownPropertyKeys.Thumbnail]);
        Assert.Equal(firstPng, secondPng);

        var renderer = new UnavailableRenderer();
        var unavailable = await GatherAsync(
            new VideoProjectPreviewPlugin(options, renderer), ".prproj", content);
        Assert.DoesNotContain(KnownPropertyKeys.Thumbnail, unavailable.Keys);
        Assert.Equal(0, renderer.CallCount);

        var metadata = await GatherAsync(new VideoProjectMetadataPlugin(new RecordingTranslationService()), ".prproj", content);
        Assert.Equal("Premiere", metadata[VideoProjectSchema.Kind]);
        Assert.Equal("Adobe Premiere Pro", metadata[VideoProjectSchema.Application]);
        Assert.DoesNotContain(KnownPropertyKeys.Thumbnail, metadata.Keys);
    }

    [Theory]
    [InlineData(".prproj", "<not-a-project/>")]
    [InlineData(".aepx", "<AfterEffectsProject>")]
    [InlineData(".drp", "not-a-zip")]
    [InlineData(".veg", "short")]
    [InlineData(".aep", "")]
    public async Task Preview_IsOmittedForInvalidOrUnrecognizedProjects(string extension, string content)
    {
        var renderer = new RecordingRenderer();
        var result = await GatherAsync(new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, renderer),
            extension, System.Text.Encoding.UTF8.GetBytes(content));

        Assert.DoesNotContain(KnownPropertyKeys.Thumbnail, result.Keys);
        Assert.Equal(0, renderer.CallCount);
    }

    [Fact]
    public async Task Preview_IsOmittedForTruncatedProjectsWhileMetadataStillReportsThem()
    {
        var content = VideoProjectFixtures.AepWithLyingContainerSize();
        var renderer = new RecordingRenderer();
        var preview = await GatherAsync(new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, renderer),
            ".aep", content);

        Assert.DoesNotContain(KnownPropertyKeys.Thumbnail, preview.Keys);
        Assert.Equal(0, renderer.CallCount);

        var metadata = await GatherAsync(new VideoProjectMetadataPlugin(new RecordingTranslationService()), ".aep", content);
        Assert.True(Assert.IsType<bool>(metadata[VideoProjectSchema.Truncated]));
        Assert.Equal("AfterEffects", metadata[VideoProjectSchema.Kind]);
    }

    [Fact]
    public async Task Preview_IsOmittedForUnavailableRendererAndNullRendererIsRejected()
    {
        var content = VideoProjectFixtures.Resolve();
        var result = await GatherAsync(
            new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, new UnavailableRenderer()),
            ".drp", content);

        Assert.DoesNotContain(KnownPropertyKeys.Thumbnail, result.Keys);
        Assert.Throws<ArgumentNullException>(() =>
            new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, null!));
    }

    [Fact]
    public async Task Preview_PassesBoundedSummaryAndConfiguredDimensionToRenderer()
    {
        var renderer = new RecordingRenderer();
        var options = new VideoProjectPluginOptions(maxThumbnailDimension: 17, maxTimelineNames: 1);
        var content = VideoProjectFixtures.Premiere(compressed: false);

        var result = await GatherAsync(new VideoProjectPreviewPlugin(options, renderer), ".prproj", content);

        Assert.True(result.ContainsKey(KnownPropertyKeys.Thumbnail));
        Assert.Equal(17, renderer.MaxDimension);
        Assert.NotNull(renderer.Lines);
        var lines = renderer.Lines!;
        Assert.True(lines[0].IsHeading);
        Assert.Contains("Premiere", lines[0].Text, StringComparison.Ordinal);
        Assert.Contains("prproj", lines[0].Text, StringComparison.Ordinal);
        Assert.Contains(lines, line => line.Text == "Application: Adobe Premiere Pro 25.0");
        Assert.Contains(lines, line => line.Text == "Project: Main Sequence");
        Assert.Contains(lines, line => line.Text == "Timelines: 2");
        Assert.Contains(lines, line => line.Text.StartsWith("Tracks: ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Text.StartsWith("Clips: ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Text.StartsWith("Frame rate: ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Text.StartsWith("Duration: ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Text.StartsWith("Resolution: ", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Text == "Timeline names" && line.IsHeading);
        Assert.Contains(lines, line => line.Text == "Main Sequence");
        Assert.DoesNotContain(lines, line => line.Text == "B-Roll");
    }

    [Fact]
    public async Task Preview_OmitsFactsThatAreAbsent()
    {
        var renderer = new RecordingRenderer();
        var content = VideoProjectFixtures.Vegas();
        var result = await GatherAsync(
            new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, renderer), ".veg", content);

        Assert.True(result.ContainsKey(KnownPropertyKeys.Thumbnail));
        var lines = Assert.IsAssignableFrom<IReadOnlyList<VideoProjectPreviewLine>>(renderer.Lines);
        Assert.Contains(lines, line => line.Text == "Application: VEGAS Pro 8");
        Assert.DoesNotContain(lines, line => line.Text.StartsWith("Project: ", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Text.StartsWith("Frame rate: ", StringComparison.Ordinal));
        Assert.DoesNotContain(lines, line => line.Text == "Timeline names");
    }

    [Fact]
    public async Task Preview_Cancellation_IsHonoured()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var renderer = new RecordingRenderer();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => GatherAsync(
            new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, renderer),
            ".prproj", VideoProjectFixtures.Premiere(compressed: false), source.Token));

        Assert.Equal(0, renderer.CallCount);
    }

    [Fact]
    public async Task Preview_SkipsUnsupportedExtensionWithoutReading()
    {
        var renderer = new RecordingRenderer();
        var result = await GatherAsync(
            new VideoProjectPreviewPlugin(VideoProjectPluginOptions.Default, renderer),
            ".txt", VideoProjectFixtures.Premiere(compressed: false));

        Assert.DoesNotContain(KnownPropertyKeys.Thumbnail, result.Keys);
        Assert.Equal(0, renderer.CallCount);
    }

    private static async Task<Dictionary<string, object>> GatherAsync(IMetadataGatherer gatherer,
        string extension, byte[] content, CancellationToken token = default)
    {
        using var source = new ByteArrayMetadataStream(content);
        using var input = new MetadataGatheringInput("fixture" + extension, source);
        var properties = new Dictionary<string, object>();
        await gatherer.GatherAsync(MetadataTarget.FilePath("fixture" + extension), properties, input, token);
        return properties;
    }

    private sealed class RecordingRenderer : IVideoProjectThumbnailRenderer
    {
        public bool IsAvailable => true;
        public IReadOnlyList<VideoProjectPreviewLine>? Lines { get; private set; }
        public int MaxDimension { get; private set; }
        public int CallCount { get; private set; }

        public Task<byte[]?> RenderAsync(IReadOnlyList<VideoProjectPreviewLine> lines, int maxDimension,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            Lines = lines;
            MaxDimension = maxDimension;
            return Task.FromResult<byte[]?>([0x89, 0x50, 0x4E, 0x47]);
        }
    }

    private sealed class UnavailableRenderer : IVideoProjectThumbnailRenderer
    {
        public bool IsAvailable => false;
        public int CallCount { get; private set; }

        public Task<byte[]?> RenderAsync(IReadOnlyList<VideoProjectPreviewLine> lines, int maxDimension,
            CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult<byte[]?>(null);
        }
    }
}
