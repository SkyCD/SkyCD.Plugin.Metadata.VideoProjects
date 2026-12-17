using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Metadata.VideoProjects.Models;

namespace SkyCD.Plugin.Metadata.VideoProjects.Export;

/// <summary>Renders the bounded structure summary of a video project to an encoded PNG thumbnail.</summary>
public interface IVideoProjectThumbnailRenderer
{
    /// <summary>False when the host has no usable rasterizer, so no page image can be produced.</summary>
    bool IsAvailable { get; }

    /// <summary>Returns encoded PNG bytes, or null when no image can be produced.</summary>
    Task<byte[]?> RenderAsync(
        IReadOnlyList<VideoProjectPreviewLine> lines,
        int maxDimension,
        CancellationToken cancellationToken);
}
