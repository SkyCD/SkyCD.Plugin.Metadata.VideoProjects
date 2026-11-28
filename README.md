# Video Project Metadata for SkyCD

See application version, timelines, tracks, clips, frame rate, duration and media reference counts when present.

## Install and use

Open **Options → Plugins → Browse** in SkyCD 3. Search for **Video Project Metadata**, install it, and restart SkyCD. Scan or rescan the media you want the plugin to inspect.

## Supported formats

- [Adobe Premiere Pro projects (`.prproj`)](https://helpx.adobe.com/premiere-pro/using/creating-changing-projects.html)
- [Adobe After Effects projects (`.aep`, `.aepx`)](https://helpx.adobe.com/mena_en/after-effects/desktop/work-with-projects/after-effects-projects/projects.html)
- [DaVinci Resolve project and timeline exports (`.drp`, `.drt`)](https://www.blackmagicdesign.com/support/family/davinci-resolve-and-fusion)
- [VEGAS Pro projects (`.veg`)](https://help.magix-hub.com/video/vegas/21/en/content/topics/save.htm)

## Run the tests

With the .NET 10 SDK and read access to the SkyCD GitHub Packages NuGet source, run:

    dotnet test tests/SkyCD.Plugin.Metadata.VideoProjects.Tests/SkyCD.Plugin.Metadata.VideoProjects.Tests.csproj -c Release

## License

[MIT](LICENSE). The [original SkyCD notice](NOTICE-SkyCD-BSD-2-Clause.txt) applies to code extracted from SkyCD. Bundled dependencies retain their own licenses.
