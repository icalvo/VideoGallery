# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Configurable plugin injection via `plugin.props` / `VideoGalleryPluginProject` (replaces hardcoded wrapper path)
- Explicit plugin loading through `Plugin:Path`, `Plugin:Assembly`, or a `plugins/` folder
- `VideoGallery.Abstractions` is packable and publishable to GitHub Packages (`abstractions-v*` tags)
- `dotnet new` templates: `vg-plugin` (plugin-only) and `vg-wrapper` (submodule product layout)
- Plugin locator unit tests
- Tag Categories management view (`/TagCategories`) with create, update, delete (with confirmation modal when tags exist), and tag-count links to anchors in the Tags view

### Changed
- Plugin discovery prefers explicit configuration over scanning host output DLLs
- Plugin types must expose a public parameterless constructor (excludes DI-only types such as `Application`)
- Tags view: card-based tag creation per category, delete-tag button with confirmation modal when videos are tagged, centered category headings, padded tag cards, and empty categories shown
- Video detail view: replaced broken Dropbox iframe with an HTML5 `<video>` player backed by Dropbox temporary stream links, and reorganized into a responsive two-column layout with unified Details form
- Video grid: moved watch recording, saved-query rename (via pencil icon on non-default queries), and save-query into modal dialogs; ascending View date sort now orders unwatched videos first, then unknown-date watches, then oldest to newest (with descending as the mirror)
- Round delete/edit badge controls (remove a tag from a video, rename/delete a saved query, delete a tag) use a flat thin black border instead of the beveled button edge and consistent `×` glyph
- CommandLine: replaced the `list` verb with `query` (using website query syntax, starting with the `Standard` query), `sort <field> [asc|desc]` (using the website's `VideoContext.AddSorting`), `next`, and `prev` (paginated listing with page-offset row numbers)

### Deprecated
- N/A

### Removed
- N/A

### Fixed
- Prevent HTTP 431 on `/signin-oidc` after token expiry/restart by returning `401` (without correlation cookies) on unauthenticated `/api/*` requests, rejecting expired tokens in `CookieEvents`, and disabling redundant `SaveTokens` in the auth cookie
- `Tag` validation now requires `:` at index 1 and anchors its regex to the full string; unsaved `Tag` equality falls back to `Name` so multiple unsaved tags aren't collapsed in `HashSet<Tag>`
- `QueryableExtensions.Sort` checks `q.Expression.Type` before calling `ThenBy` so sorting works on both EF Core and in-memory `IQueryable`

### Security
- Implemented OpenID Connect authentication
- User secrets management for sensitive configuration
- Token management with Duende.AccessTokenManagement

## [0.1.0] - 2025-11-15

### Added
- Initial project structure with solution and projects
- Core abstractions layer with interfaces
- Library project with domain models
- CommandLine project for CLI operations
- Website project for web interface
- Tests project with xUnit
- Entity Framework migrations for database schema
- Basic video entity with properties: filename, duration, sequences, comments
- Tag entity with category support
- Watch entity for tracking viewing history
- Video context for database operations
- Interactive shell with contextual commands
- Spectre.Console integration for beautiful CLI output
- Configuration via user secrets and appsettings
- Launch configuration for web application
- PowerShell run script for quick startup

[unreleased]: https://github.com/yourusername/VideoGallery/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/yourusername/VideoGallery/releases/tag/v0.1.0

