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
}
