# MyPlugin

VideoGallery plugin-only project (no VideoGallery source required).

## Build

1. Authenticate to GitHub Packages if needed (`dotnet nuget add source` with a PAT that has `read:packages`).
2. `dotnet build`
3. Copy `bin/Debug/net11.0/MyPlugin.dll` into the VideoGallery host `plugins/` folder, **or** set:

```json
"Plugin": {
  "Assembly": "MyPlugin"
}
```

or:

```json
"Plugin": {
  "Path": "C:\\path\\to\\MyPlugin.dll"
}
```

For CLI user secrets:

```bash
dotnet user-secrets set "Plugin:Assembly" "MyPlugin" --project path/to/CommandLine.csproj
```

## Dual development with VideoGallery

If you also change VideoGallery itself, prefer the wrapper template (`dotnet new vg-wrapper`) or a sibling checkout with `src/plugin.props` (see VideoGallery README).
