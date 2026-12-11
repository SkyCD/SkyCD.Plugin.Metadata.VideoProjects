using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.VideoProjects.Exceptions;
using SkyCD.Plugin.Metadata.VideoProjects.Models;
using SkyCD.Plugin.Metadata.VideoProjects.Parsing;

namespace SkyCD.Plugin.Metadata.VideoProjects;

/// <summary>
/// Publishes editing facts from video project files: the application and its version, the project title, the
/// timelines, track, clip and item counts, frame rate, duration and resolution, plus how many media files the
/// project references. Referenced media are only counted; they are never opened.
/// </summary>
/// <remarks>
/// Each format is recognized by its container bytes rather than by the extension, so a renamed or unrelated
/// file yields no values. A damaged or unsupported project also yields no values instead of a failure, so a
/// scan never stops on one file. A bound the project itself exceeds is not swallowed: the host records that
/// this provider refused to read the file.
/// </remarks>
public sealed class VideoProjectMetadataPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Video Project Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int ProviderPriority = 10;

    private readonly VideoProjectPluginOptions options;

    public VideoProjectMetadataPlugin()
        : this(VideoProjectPluginOptions.Default)
    {
    }

    public VideoProjectMetadataPlugin(VideoProjectPluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => VideoProjectSchema.MetadataSchemaId;
    public int OutputSchemaVersion => VideoProjectSchema.MetadataSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => VideoProjectSchema.MetadataPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => VideoProjectSchema.MetadataUnits;
    public IReadOnlyList<string> SupportedExtensions => VideoProjectSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => VideoProjectSchema.ContentTypes;
    public int GatheringPriority => ProviderPriority;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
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

        input.Progress?.Report(new MediaProgress(0.8));
        if (facts is not null)
            WriteProperties(properties, facts);
        input.Progress?.Report(new MediaProgress(1));
        return facts is null ? MetadataGatheringResult.Skip(SourceId) : MetadataGatheringResult.Success(SourceId);
    }

    /// <summary>Projects the recovered facts onto the published schema, omitting everything absent.</summary>
    private static void WriteProperties(IDictionary<string, object> properties, VideoProjectFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);

        properties[VideoProjectSchema.Kind] = facts.Kind;
        properties[VideoProjectSchema.Format] = facts.Format;
        properties[VideoProjectSchema.Application] = facts.Application;

        AddText(properties, VideoProjectSchema.ApplicationVersion, facts.ApplicationVersion);
        AddText(properties, VideoProjectSchema.ProjectTitle, facts.ProjectTitle);
        AddInteger(properties, VideoProjectSchema.TimelineCount, facts.TimelineCount);
        AddText(properties, VideoProjectSchema.TimelineNames,
            facts.TimelineNames.Count > 0 ? string.Join("; ", facts.TimelineNames) : null);
        AddInteger(properties, VideoProjectSchema.TrackCount, facts.TrackCount);
        AddInteger(properties, VideoProjectSchema.ClipCount, facts.ClipCount);
        AddInteger(properties, VideoProjectSchema.ItemCount, facts.ItemCount);
        AddInteger(properties, VideoProjectSchema.MediaFileCount, facts.MediaFileCount);

        if (facts.FrameRate is > 0)
        {
            properties[VideoProjectSchema.FrameRate] = facts.FrameRate.Value;
        }

        if (facts.DurationSeconds is > 0)
        {
            properties[VideoProjectSchema.Duration] = facts.DurationSeconds.Value;
        }

        AddText(properties, VideoProjectSchema.Resolution, facts.Resolution);

        if (facts.IsTemplate is true)
        {
            properties[VideoProjectSchema.IsTemplate] = true;
        }

        if (facts.Truncated)
        {
            properties[VideoProjectSchema.Truncated] = true;
        }

    }

    private static void AddText(IDictionary<string, object> properties, string key, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            properties[key] = text;
        }
    }

    private static void AddInteger(IDictionary<string, object> properties, string key, long? value)
    {
        if (value is >= 0)
        {
            properties[key] = value.Value;
        }
    }
}
