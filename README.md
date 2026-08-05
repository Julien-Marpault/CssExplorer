# CSS Explorer

[![Visual Studio Marketplace](https://vsmarketplacebadges.dev/version-short/JulienMarpault.CSSExplorerVS.svg?style=for-the-badge&colorA=6E6E6E&colorB=8257C8)](https://marketplace.visualstudio.com/items?itemName=JulienMarpault.CSSExplorerVS)
[![Installs](https://vsmarketplacebadges.dev/installs-short/JulienMarpault.CSSExplorerVS.svg?style=for-the-badge&colorA=6E6E6E&colorB=8257C8)](https://marketplace.visualstudio.com/items?itemName=JulienMarpault.CSSExplorerVS)

A Visual Studio extension providing CSS custom property tooling: **Go to Definition (F12)**, **inline color swatches**, **syntax highlighting**, and **hover tooltips** with resolved value chains. Compatible with **Visual Studio 2022** and **Visual Studio 2026**.

> [!TIP]
> ### [Install CSS Explorer from the Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=JulienMarpault.CSSExplorerVS)
>
> One click, no configuration, no Node.js dependency.

## Why?

Visual Studio ships with a built-in CSS Language Server that provides IntelliSense and hover. However, **Go to Definition for CSS custom properties does not work** — pressing F12 on `var(--my-variable)` does nothing. Color previews don't resolve `var()` references either. CSS Explorer fills these gaps.

## Features

- **Go to Definition** (F12) on `var(--custom-property)` — jumps to the declaration, even across files
- **Inline color swatches** — colored squares before `var(--xxx)` references and color literals
- **Hover tooltip** — shows the resolved value chain and source location for `var(--xxx)`, with VS theme support
- **Syntax highlighting** — custom property names highlighted in declarations
- Same-file declarations prioritized, `.min.css` files excluded
- All CSS color formats supported: hex, named, rgb, hsl, hwb, lab, lch, oklab, oklch, `color()`, `color-mix()`

### Supported File Types

| Extension | Language |
|-----------|----------|
| `.css`    | CSS      |
| `.scss`   | SCSS     |
| `.less`   | Less     |
| `.html`   | HTML     |
| `.razor`  | Razor    |
| `.cshtml` | CSHTML   |

## Requirements

- **Visual Studio 2022 or 2026** (Community, Professional, or Enterprise)

## Installation

### From the Visual Studio Marketplace

**[marketplace.visualstudio.com/items?itemName=JulienMarpault.CSSExplorerVS](https://marketplace.visualstudio.com/items?itemName=JulienMarpault.CSSExplorerVS)**

Or from inside the IDE:

1. Open Visual Studio
2. Go to **Extensions > Manage Extensions**
3. Search for **CSS Explorer**
4. Click **Install** and restart VS

### From a `.vsix` file

Download the latest `.vsix` from [Releases](../../releases), then either:

- Double-click the `.vsix` file, or
- Use the command line:

```powershell
# Locate your Visual Studio IDE folder, whatever the edition or install drive
$ide = Split-Path (& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property productPath)

& "$ide\VSIXInstaller.exe" CssExplorer.vsix
```

The snippets below reuse the `$ide` variable set above.

### Update

VSIXInstaller doesn't overwrite an existing installation. Uninstall first, then reinstall:

```powershell
& "$ide\VSIXInstaller.exe" /uninstall:CssExplorerVS
& "$ide\VSIXInstaller.exe" /force CssExplorer.vsix
& "$ide\devenv.exe" /updateConfiguration
```

### Uninstall

```powershell
& "$ide\VSIXInstaller.exe" /uninstall:CssExplorerVS
```

## Building from Source

### Prerequisites

- [.NET SDK 10.0.300+](https://dotnet.microsoft.com/download)
- Visual Studio 2026 with the **Visual Studio extension development** workload

### Build

```powershell
dotnet build
```

### Run Tests

The test project is a standalone xUnit v3 / MTP executable — `dotnet test` (VSTest) finds no tests. Run the exe directly:

```powershell
& '.\tests\CssExplorer.Tests\bin\Debug\net48\CssExplorer.Tests.exe'
```

Or run a single test:

```powershell
& '.\tests\CssExplorer.Tests\bin\Debug\net48\CssExplorer.Tests.exe' --filter-method '*TryParse_Hex6*'
```

### Debug in Experimental Instance

Install the VSIX into the VS experimental instance:

```powershell
# Locate your Visual Studio IDE folder, whatever the edition or install drive
$ide = Split-Path (& "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -property productPath)

& "$ide\VSIXInstaller.exe" /force ".\src\CssExplorer\.vsix" /rootSuffix:Exp
```

After the first install, force VS to detect the new extension:

```powershell
& "$ide\devenv.exe" /RootSuffix Exp /updateConfiguration
```

Then launch VS in experimental mode:

```powershell
& "$ide\devenv.exe" /RootSuffix Exp /Log
```

For subsequent updates, uninstall then reinstall:

```powershell
& "$ide\VSIXInstaller.exe" /uninstall:CssExplorerVS /rootSuffix:Exp
& "$ide\VSIXInstaller.exe" /force ".\src\CssExplorer\.vsix" /rootSuffix:Exp
& "$ide\devenv.exe" /RootSuffix Exp /updateConfiguration
```

If VS still shows stale behavior, clear the MEF cache:

```powershell
Remove-Item "$env:LOCALAPPDATA\Microsoft\VisualStudio\18.0_*Exp\ComponentModelCache\*" -Recurse -Force
```

### Diagnostic Logging

Logging is **disabled by default** — end users never write log files. To enable it, set the `CSSEXPLORER_DEBUG` environment variable to `1`, then restart Visual Studio (the flag is read once at extension load):

```powershell
# Enable for the current user (persists across sessions)
[Environment]::SetEnvironmentVariable('CSSEXPLORER_DEBUG', '1', 'User')

# Or just for one VS session, from the same terminal:
$env:CSSEXPLORER_DEBUG = '1'
& "$ide\devenv.exe"
```

Events (F12 navigation, command handling) are then appended to `%TEMP%\CssExplorer.log`. To turn it off, remove the variable and restart VS:

```powershell
[Environment]::SetEnvironmentVariable('CSSEXPLORER_DEBUG', $null, 'User')
```

## Architecture

```
src/CssExplorer/
├── Parsing/           CSS text parsing and data models
├── Indexing/          Workspace scanning and declaration index
├── Navigation/        F12 Go to Definition
├── Adornments/        Color swatches, tooltips, syntax highlighting
├── CssExplorerPackage.cs        Extension entry point (AsyncPackage)
├── CssContentTypeDefinitions.cs Content type constants
tests/CssExplorer.Tests/         Unit tests (xUnit + FluentAssertions + NSubstitute)
```

### Entry Point

Start reading from **`CssExplorerPackage.cs`** — the `AsyncPackage` that bootstraps the extension and declares MEF binding paths. From there, VS discovers the MEF-exported components listed below.

### Parsing

| File | Purpose |
|------|---------|
| `CssCustomPropertyDeclaration.cs` | Data model for a `--property: value` declaration |
| `CssCustomPropertyLocation.cs` | Location (file, line, column) with resolved value |
| `CssCustomPropertyParser.cs` | Extracts declarations from CSS text |
| `CssNumericToken.cs` | Value object for CSS numeric tokens with unit (%, deg, rad, turn, grad) |
| `CssColorParser.cs` | Parses all CSS color formats to `System.Windows.Media.Color` |

### Indexing

| File | Purpose |
|------|---------|
| `CssCustomPropertyIndex.cs` | Indexes all declarations across workspace files |
| `CssCustomPropertyIndexCache.cs` | MEF singleton — caches the index with background disk scanning (5s TTL) and active buffer overlay |
| `IWorkspaceScanner.cs` | Abstraction for scanning CSS files in the workspace |
| `SolutionWorkspaceScanner.cs` | VS implementation — scans solution directory for CSS/SCSS/Less files |

### Navigation

| File | Purpose |
|------|---------|
| `CssGoToDefinitionHandler.cs` | F12 handler: finds `var(--xxx)` under cursor, navigates to declaration |
| `CssGoToDefinitionCommandHandler.cs` | MEF command handler wiring for F12 |
| `CssGoToDefinitionKeyProcessor.cs` | Key processor factory for F12 shortcut |
| `CssVariableReferenceLocator.cs` | Locates `var(--xxx)` references at a buffer position |
| `INavigationService.cs` | Abstraction for file/line navigation |
| `VsNavigationService.cs` | VS implementation — opens file and positions cursor |

### Adornments

| File | Purpose |
|------|---------|
| `CssColorResolver.cs` | Resolves `var()` chains recursively to a final color |
| `CssColorAdornmentTagger.cs` | Inline color swatches for `var()` references and color literals |
| `CssCustomPropertyQuickInfoSource.cs` | Hover tooltip with resolved value chain and source location |
| `CssCustomPropertyTagger.cs` | Syntax highlighting for custom property names |
| `CssCustomPropertyClassificationDefinition.cs` | MEF classification type for custom property highlighting |

### Design Decisions

- **No LSP, no Node.js** — VS 2026's built-in CSS Language Server blocks second clients. Pure MEF components bypass this limitation.
- **Regex over AST** — CSS custom properties have a simple, unambiguous syntax. A full parser would add complexity without benefit.
- **Background scanning with caching** — The workspace is scanned on a background thread (`Task.Run`) with a 5-second TTL cache. The active buffer is overlaid on the cached index so edits are reflected before saving. Taggers use 300ms debounce to avoid redundant updates during rapid typing.
- **Testable by design** — All logic is behind interfaces (`IWorkspaceScanner`), tested without VS runtime. 92 tests cover parsing, color resolution, and variable chain resolution.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Write tests first (TDD)
4. Ensure all tests pass: `& '.\tests\CssExplorer.Tests\bin\Debug\net48\CssExplorer.Tests.exe'`
5. Submit a pull request

## License

[MIT](LICENSE)
