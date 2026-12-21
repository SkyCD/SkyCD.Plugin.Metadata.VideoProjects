using SkyCD.SDK.Scanning.Metadata.Gathering;
using SkyCD.SDK.Attributes;
using Xunit;

namespace SkyCD.Plugin.Metadata.VideoProjects.Tests;

public sealed class PluginAssemblyTests
{
    [Fact]
    public void AssemblyExposesPluginCapabilities()
    {
        var capability = typeof(VideoProjectMetadataPlugin);
        Assert.True(typeof(IMetadataGathererCapability).IsAssignableFrom(capability));
        Assert.IsAssignableFrom<IMetadataGathererCapability>(new VideoProjectPreviewPlugin());
        Assert.Contains(capability.Assembly.GetCustomAttributesData(),
            attribute => attribute.AttributeType == typeof(PluginIdAttribute));
    }
}
