name: Build plugin

on:
{{Triggers}}
{{ReleaseInput}}
{{Permissions}}jobs:
  build:
    runs-on: windows-latest

    steps:
      - name: Checkout
        uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.x'

      - name: Resolve version
        id: version
        shell: pwsh
        run: |
          $version = & ./eng/version.ps1
          "version=$version" >> $env:GITHUB_OUTPUT
          Write-Host "Plugin version: $version"

      - name: Resolve BetterLyrics host release
        id: host
        shell: pwsh
        env:
          GH_TOKEN: ${{ secrets.GITHUB_TOKEN }}
        run: |
          try {
            $headers = @{ Authorization = "Bearer $env:GH_TOKEN"; 'User-Agent' = 'betterlyrics-plugin' }
            $release = Invoke-RestMethod -Uri 'https://api.github.com/repos/jayfunc/BetterLyrics/releases/latest' -Headers $headers
            "tag=$($release.tag_name)" >> $env:GITHUB_OUTPUT
          }
          catch {
            "tag=latest" >> $env:GITHUB_OUTPUT
          }

      - name: Cache BetterLyrics host manifest
        uses: actions/cache@v4
        with:
          path: .host
          key: betterlyrics-host-${{ steps.host.outputs.tag }}

      - name: Resolve BetterLyrics host manifest
        shell: pwsh
        env:
          GITHUB_TOKEN: ${{ secrets.GITHUB_TOKEN }}
        run: ./eng/get-host.ps1 -OutputDir .host

      - name: Build and pack
        shell: pwsh
        run: |
          dotnet build "./{{PluginId}}/{{PluginId}}.csproj" -c Release -p:Version="${{ steps.version.outputs.version }}" -p:BetterLyricsHostDir="$PWD/.host"

      - name: Upload plugin package
        uses: actions/upload-artifact@v4
        with:
          name: {{PluginId}}.v${{ steps.version.outputs.version }}
          path: {{PluginId}}/Dist/*.blp
          if-no-files-found: error
{{ReleaseStep}}