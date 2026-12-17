using SkyCD.SDK.Properties;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.VideoProjects.Exceptions;
using SkyCD.Plugin.Metadata.VideoProjects.Export;
using SkyCD.Plugin.Metadata.VideoProjects.Models;
using SkyCD.Plugin.Metadata.VideoProjects.Parsing;

namespace SkyCD.Plugin.Metadata.VideoProjects;

/// <summary>
/// Draws a bounded structure page for a video project from the facts the reader collected: kind and format,
/// application and version, project title, timeline, track and clip counts, frame rate, duration, resolution
/// and the collected timeline names. A file that is unrecognized, damaged or cut short gets no page and the
/// metadata result is unaffected.
/// </summary>
public sealed class VideoProjectPreviewPlugin : IMetadataGatherer
{
    public string SourceId => VideoProjectSchema.PreviewSchemaId;
    public string DisplayName => "Video Project Preview";
    public bool IsSupported(MetadataGatheringInput input) =>
        input.MatchesFile(SupportedExtensions, ContentTypes);

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    /// <summary>Above the metadata plugin's priority, so this structure page wins the list thumbnail.</summary>
    internal const int PreviewPriority = 20;

    private readonly VideoProjectPluginOptions options;
    private readonly IVideoProjectThumbnailRenderer renderer;

    public VideoProjectPreviewPlugin()
        : this(VideoProjectPluginOptions.Default, new SkiaVideoProjectThumbnailRenderer())
    {
    }

    public VideoProjectPreviewPlugin(VideoProjectPluginOptions options)
        : this(options, new SkiaVideoProjectThumbnailRenderer())
    {
    }

    /// <summary>Hosts and tests may supply their own renderer.</summary>
    public VideoProjectPreviewPlugin(VideoProjectPluginOptions options, IVideoProjectThumbnailRenderer renderer)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
    }

    public IReadOnlyList<string> SupportedExtensions => VideoProjectSchema.Extensions;
    private static IReadOnlyList<string> ContentTypes => VideoProjectSchema.ContentTypes;
    public int GatheringPriority => PreviewPriority;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!IsSupported(input))
            return MetadataGatheringResult.Skip(SourceId);

        VideoProjectFacts? facts;
        try
        {
            input.Progress?.Report(new MediaProgress(0.2));
            facts = await VideoProjectReader
                .ReadAsync(input, options, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (VideoProjectDecodeException)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }
        catch (VideoProjectLimitExceededException)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (facts is null || facts.Truncated || !renderer.IsAvailable)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        var lines = BuildLines(facts, options);
        if (lines.Count == 0)
        {
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(0.8));
        var png = await renderer.RenderAsync(lines, options.MaxThumbnailDimension, cancellationToken)
            .ConfigureAwait(false);
        input.Progress?.Report(new MediaProgress(1));

        if (png is null || png.Length == 0)
            return MetadataGatheringResult.Skip(SourceId);

        properties[KnownPropertyKeys.Thumbnail] = png;
        return MetadataGatheringResult.Success(SourceId);
    }

    /// <summary>Builds the bounded label lines from the already-collected facts, omitting absent values.</summary>
    internal static IReadOnlyList<VideoProjectPreviewLine> BuildLines(
        VideoProjectFacts facts, VideoProjectPluginOptions options)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(options);

        var lines = new List<VideoProjectPreviewLine>
        {
            new(facts.Kind + " \u2014 " + facts.Format, true),
            new(BuildApplication(facts), false)
        };

        AddText(lines, "Project", facts.ProjectTitle);
        AddCount(lines, "Timelines", facts.TimelineCount);
        AddCount(lines, "Tracks", facts.TrackCount);
        AddCount(lines, "Clips", facts.ClipCount);

        if (facts.FrameRate is > 0)
        {
            lines.Add(new(string.Create(CultureInfo.InvariantCulture,
                $"Frame rate: {facts.FrameRate.Value:0.###} fps"), false));
        }

        if (facts.DurationSeconds is > 0)
        {
            lines.Add(new(string.Create(CultureInfo.InvariantCulture,
                $"Duration: {facts.DurationSeconds.Value:0.###} s"), false));
        }

        AddText(lines, "Resolution", facts.Resolution);

        var names = new List<string>();
        foreach (var name in facts.TimelineNames)
        {
            if (names.Count >= options.MaxTimelineNames)
                break;
            if (!string.IsNullOrWhiteSpace(name))
                names.Add(name);
        }

        if (names.Count > 0)
        {
            lines.Add(new("Timeline names", true));
            foreach (var name in names)
            {
                lines.Add(new(name, false));
            }
        }

        return lines;
    }

    private static string BuildApplication(VideoProjectFacts facts)
    {
        var version = facts.ApplicationVersion?.Trim();
        return string.IsNullOrEmpty(version)
            ? "Application: " + facts.Application
            : "Application: " + facts.Application + " " + version;
    }

    private static void AddText(List<VideoProjectPreviewLine> lines, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            lines.Add(new(label + ": " + value, false));
    }

    private static void AddCount(List<VideoProjectPreviewLine> lines, string label, long? value)
    {
        if (value is >= 0)
            lines.Add(new(string.Create(CultureInfo.InvariantCulture, $"{label}: {value.Value}"), false));
    }
}
