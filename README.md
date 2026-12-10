# BetterLyrics.Plugins.Generator

Interactive generator for [BetterLyrics](https://github.com/jayfunc/BetterLyrics) plugin repositories.

`blp-new` asks a few questions and writes a complete, buildable repository:

- a plugin project with the right id, namespace, metadata and capability interface;
- `eng/` scripts that resolve the BetterLyrics host manifest, compute the version and pack the `.blp`;
- an optional GitHub Actions workflow that builds on every push and publishes releases;
- README, `.gitignore`, `LICENSE` and a `.slnx` solution.

## Install

```shell
dotnet tool install --global BetterLyrics.Plugins.Generator
```

Requires the .NET 10 SDK.

## Use

```shell
blp-new
```

The wizard walks through:

1. **Capability** - lyrics source, translator, transliterator, post-processor or AI service.
2. **Identity** - name, title, author, description and GitHub repository.
3. **Build** - GitHub Actions plus local scripts, or local scripts only.
4. **Versioning** - manual, git tag, calendar, build number or a custom token expression.
5. **Output** - target folder, git initialization and opening the solution.

Every prompt can be skipped with command-line options:

```shell
blp-new --capability source --name MySource --pipeline github ^
        --version-strategy run --output C:\Plugins\MySource --yes
```

Run `blp-new --help` for the full option list.

### Generated layout

```
<root>/
  BetterLyrics.Plugins.<Capability>.<Name>/
    <id>.csproj
    Plugin.cs
    Config.cs
  <id>.slnx
  eng/
    get-host.ps1      Resolves BetterLyrics.WinUI3.deps.json for dependency trimming
    version.ps1       Single source of truth for the plugin version
    build.ps1/.cmd    Host manifest + version + build + pack
  .github/workflows/build.yml   Optional CI build/release
  README.md
  .gitignore
  LICENSE
```

## Version rules

| Rule | Result |
| --- | --- |
| Manual | Uses `<Version>` from the project file. |
| Git tag | `v1.2.3` becomes `1.2.3`; the workflow runs on tag pushes. |
| Calendar | UTC date such as `2026.12.10`. |
| Build number | `1.0.<GITHUB_RUN_NUMBER>`, unique per CI run. |
| Custom | Tokens `{tag}`, `{run_number}`, `{short_sha}`, `{base}` and `{date:yyyy.MM.dd}`. |

The chosen rule is written into `eng/version.ps1`; edit the marked block to change it later. Local builds fall back
to the project version when a rule needs CI data.

## Host manifest

Packing trims the assemblies that BetterLyrics already provides, so it needs the host's
`BetterLyrics.WinUI3.deps.json`. `eng/get-host.ps1` looks for it in this order:

1. a sibling `BetterLyrics` checkout (or `-HostDir`);
2. an existing `.host` folder;
3. the `BetterLyrics.WinUI3.deps.json` asset on the latest BetterLyrics release;
4. the release test package, extracting the manifest from the `.msixbundle`.

Step 4 is slower (about 330 MB). Add the manifest as a release asset in the BetterLyrics repository to make plugin CI
downloads cheap.

## Build and test

```shell
dotnet build BetterLyrics.Plugins.Generator.slnx
dotnet test tests/BetterLyrics.Plugins.Generator.Core.Tests
dotnet pack src/BetterLyrics.Plugins.Generator -c Release
```

`BetterLyrics.Plugins.Generator.Core` contains the generator and has no UI dependencies, so other hosts (for example a
future Visual Studio extension) can reuse it.

## Continuous integration

`ci.yml` runs on every push to `main`, every pull request and manual dispatch. It has no path filters: documentation
changes run the same tests and pack because `README.md` is embedded in the NuGet package.

## Releasing

`publish.yml` tests, packs and publishes the tool with NuGet **Trusted Publishing** when a `v*` tag is pushed or a
version is dispatched manually. No long-lived NuGet API key is stored.

Configure both sides once:

1. On nuget.org open **Trusted Publishing** and add a policy:
   - **Package owner**: the account or organization that owns the `BetterLyrics.*` packages;
   - **Repository owner**: `BetterLyrics`;
   - **Repository**: `BetterLyrics.Plugins.Generator`;
   - **Workflow file**: `publish.yml` (file name only);
   - **Environment**: leave empty;
   - **Scopes**: allow pushing new packages and new versions, glob `BetterLyrics.Plugins.Generator`.
2. In GitHub, add an Actions secret `NUGET_USER` whose value is the nuget.org **username** (profile name, not email).
   `NuGet/login@v1` exchanges a short-lived OIDC token for a one-hour API key.

```shell
git tag v0.1.0
git push origin v0.1.0
```

The package version comes from the tag; the version in the project file is only a local fallback. The first publish
creates the package and activates the policy for this repository.

## License

MIT. Generated plugins are licensed under GPL-3.0 because they reference the GPL-3.0 `BetterLyrics.Sdk`.
