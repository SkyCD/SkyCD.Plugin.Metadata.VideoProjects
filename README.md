[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.Metadata.VideoProjects?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.Metadata.VideoProjects?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/nuget.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/actions/workflows/nuget.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# Video Project Metadata

SkyCD can catalog the project files you keep from your video editing work. When you scan a folder,
this plugin reads what each project file says about itself: the editing application that saved it
and its version, the project title, the number of timelines, tracks, clips and items, the frame
rate, duration and resolution, and how many media files the project references. The referenced
media are only counted, never opened, so a project that points at footage you no longer have still
yields its facts. Everything is read locally from the file; there is no online lookup and no
account.

Supported applications and file endings:

- [Adobe Premiere Pro](https://www.adobe.com/products/premiere.html) projects (`.prproj`)
- [Adobe After Effects](https://www.adobe.com/products/aftereffects.html) projects (`.aep`, `.aepx`)
- [DaVinci Resolve](https://www.blackmagicdesign.com/products/davinciresolve) projects and templates (`.drp`, `.drt`)
- [VEGAS Pro](https://www.vegascreativesoftware.com/us/vegas-pro/) projects (`.veg`)

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "Video Project Metadata" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

Version 0.1.4 and newer need SkyCD 3.0.3 or newer.

### Manual installation

1. Download the latest `SkyCD.Plugin.Metadata.VideoProjects.<version>.nupkg` from the
   [releases page](https://github.com/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the contents of its `lib/` folder into a
   new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

Releases also feed the marketplace:
[plugins.json manifest](https://skycd.github.io/SkyCD.Plugin.Metadata.VideoProjects/plugins.json)
and [NuGet service index](https://skycd.github.io/SkyCD.Plugin.Metadata.VideoProjects/index.json).

## Usage

The plugin adds no window of its own. It answers SkyCD's metadata collection, which runs while you
scan a folder, and the **Fill missing data…** wizard for files you select afterwards.

1. Scan or rescan the folder that holds your editing projects, for example a folder containing
   `My Documentary.prproj`.
2. After the scan, each project file's catalog entry carries the values the project file provides:
   `Kind` (`Premiere`, `AfterEffects`, `Resolve` or `Vegas`), `Format`, `Application`,
   `ApplicationVersion`, `ProjectTitle`, `TimelineCount`, `TimelineNames`, `TrackCount`,
   `ClipCount`, `ItemCount`, `MediaFileCount`, `FrameRate`, `Duration` and `Resolution`. Only the
   fields the project actually contains are filled, so an empty field stays empty rather than
   being guessed. A `.drt` template is marked with `IsTemplate`, and a project too large to walk
   completely is marked `Truncated` while still keeping the facts collected so far.
3. A project that parses successfully also gets a bounded structure-page thumbnail: kind and
   format, application and version, project title, timeline, track and clip counts, frame rate,
   duration, resolution, and a short list of timeline names. The page is drawn from the facts
   already collected, never from other project content. A damaged, truncated or unrecognized
   project gets no thumbnail, and a host without a rasterizer simply omits it; the catalog
   properties above are unaffected in either case.
4. To fill an entry that was scanned before the plugin was installed, select the project file and
   choose **Fill missing data…**. The wizard asks this plugin the same questions and writes the
   answers as ordinary catalog properties.

How the plugin treats unusual files:

- Each format is recognized by the file's contents rather than its extension, so a renamed or
  unrelated file yields no values.
- A damaged or unsupported project also yields no values instead of a failure, so a scan never
  stops on one file.
- A project that exceeds the plugin's processing limits is refused, and SkyCD records that the
  provider declined to read the file.
- Vegas Movie Studio `.vf` files are not read: no genuine sample was available to confirm their
  layout, so the plugin does not guess at the format.
- Structure thumbnails are summaries, not rendered timelines: they are limited to the collected
  facts and the configured thumbnail size and timeline-name bound.

## Contributing

- Report bugs and request features through
  [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.Metadata.VideoProjects/issues).
- To fix a bug or add a feature, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK. This plugin builds entirely from the published
  `SkyCD.SDK` NuGet package, so no SkyCD source checkout is required; restore needs read access to
  the SkyCD GitHub Packages feed.
- Build and test:
  `dotnet build src/SkyCD.Plugin.Metadata.VideoProjects/SkyCD.Plugin.Metadata.VideoProjects.csproj -c Release`
  and
  `dotnet test tests/SkyCD.Plugin.Metadata.VideoProjects.Tests/SkyCD.Plugin.Metadata.VideoProjects.Tests.csproj -c Release`.

## License

[MIT](LICENSE). Bundled dependencies retain their own licenses.