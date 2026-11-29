# VideoGallery.Abstractions

Plugin contracts for [VideoGallery](https://github.com/icalvo/VideoGallery).

Implement `ITagValidation` in a class library that references this package, build the DLL, then load it via:

- `Plugin:Path` / `Plugin:Assembly` configuration, or
- a single DLL in the host `plugins/` folder, or
- a wrapper product repo that injects your plugin project with `plugin.props` (dual-maintainer workflow).

See the [VideoGallery plugin documentation](https://github.com/icalvo/VideoGallery#plugin-development).
