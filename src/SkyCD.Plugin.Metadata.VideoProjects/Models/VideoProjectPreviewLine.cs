namespace SkyCD.Plugin.Metadata.VideoProjects.Models;

/// <summary>One bounded line of preview text; a heading line is drawn larger and bold.</summary>
public sealed record VideoProjectPreviewLine(string Text, bool IsHeading);
