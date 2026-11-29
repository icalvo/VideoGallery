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

### Changed
- Plugin discovery prefers explicit configuration over scanning host output DLLs
- Plugin types must expose a public parameterless constructor (excludes DI-only types such as `Application`)

### Deprecated
- N/A

### Removed
- N/A

### Fixed
- N/A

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

