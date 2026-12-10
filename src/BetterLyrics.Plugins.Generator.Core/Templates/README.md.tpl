# {{PluginId}}

{{Description}}

A BetterLyrics plugin ({{CapabilityDisplay}}, `{{InterfaceName}}`).

## Requirements

- .NET 10 SDK
- BetterLyrics host assemblies for packing. `eng\get-host.ps1` reuses a sibling `BetterLyrics` checkout when present;
  otherwise it downloads `BetterLyrics.WinUI3.deps.json` from the latest BetterLyrics release and falls back to the
  release package.

## Build locally

```shell
eng\build.cmd
```

`eng\build.cmd` resolves the host manifest, computes the version with `eng\version.ps1`, builds the plugin and prints
the package path. If you prefer plain `dotnet build`, run
`powershell -ExecutionPolicy Bypass -File .\eng\get-host.ps1` once first.

`BetterLyrics.DevTools` runs after every build and:

- regenerates `Langs/*.json` from the `[Display]` attributes on `Config`;
- packs `Dist/{{PluginId}}.v<version>.blp` with the assemblies provided by the host removed.

Install the `.blp` from the BetterLyrics plugin settings page.

## GitHub Actions

{{GitHubSection}}

## Versioning

{{VersionSection}}

`eng\version.ps1` is the single source of truth for both CI and local builds. Edit the marked block to change the
rule; GitHub Actions calls the script on every run.

## Settings and localization

Settings are generated from the public properties of `Config`. Labels and descriptions resolve in this order:
`Langs/<language>.json` (`Settings.<Property>.Label`, `.Desc` and `.Button`), then the `[Display]` attribute, then the
property name.

The [SDK package page](https://www.nuget.org/packages/BetterLyrics.Sdk) documents the other capabilities and the
attributes that change how settings are rendered.
