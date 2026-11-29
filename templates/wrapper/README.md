# MyProduct

Wrapper product repo for developing a VideoGallery plugin together with VideoGallery (joint debug + commits to both remotes).

## One-time setup

```bash
git init
git submodule add https://github.com/icalvo/VideoGallery.git VideoGallery
git submodule update --init --recursive
```

Open `MyProduct.slnx`. `plugin.props` injects `MyProduct` into the Website and CLI host projects.

## Develop

- Edit plugin code under `MyProduct/`
- Edit VideoGallery under `VideoGallery/`
- Commit inside `VideoGallery/` to push host changes; commit in the parent to record plugin changes and the submodule SHA

Configure user secrets on the CommandLine (and Website) projects as described in the VideoGallery README, then:

```powershell
.\Run.ps1
```

## Plugin-only alternative

If you do not need to change VideoGallery itself, use `dotnet new vg-plugin` instead.
