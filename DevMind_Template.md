# [Product Name] — Project Context  v1.0

## Project
- **Product**: [Product name and version]
- **Company**: [Company name]
- **Platform**: [C# / VB.NET], [WinForms / WPF / Console / Windows Service], .NET Framework 4.8
- **Solution**: [SolutionName.sln]

## Context
[2-3 sentences describing what this application does, who uses it, and what systems it integrates with.]

## Architecture
[Describe the major components. For each, give the file name, its role, and how it connects to other components. Example entries:]

- **Entry point**: `Program.cs` — [what happens at startup]
- **Main UI**: `MainForm.cs` — [primary user interface, key behaviors]
- **Data layer**: `DataAccess.cs` — [database/API connections, key patterns]
- **Configuration**: `AppConfig.cs` — [where settings come from, how they're stored]
- **Logging**: `Logger.cs` — [logging approach]

## Key Patterns
[Describe recurring patterns in the codebase — how errors are handled, how external systems are called, how config is loaded, etc. This helps the model understand conventions rather than treating each file in isolation.]

## File Summary
| File | Lines | Purpose |
|------|-------|---------|
| `File1.cs` | — | [brief description] |
| `File2.cs` | — | [brief description] |
[Add all significant files. Line counts help the model plan its approach.]

## Known Issues
[List known technical debt, security issues, or architectural problems. This prevents the model from "discovering" things you already know about and focuses it on new findings.]

## Dependencies
[List NuGet packages, external DLLs, COM references, or other dependencies. Helps the model understand what's available and what constraints exist.]

## Coding Standards
- **Language version**: C# 8.0 / VB.NET 16.0 — no newer syntax. This is .NET Framework 4.8.
- **Naming**: [PascalCase for publics, _camelCase for fields, etc.]
- **Error handling**: [your pattern — structured exceptions, error codes, etc.]
- **Thread model**: [UI thread rules, background work patterns]
- **Build**: [MSBuild command, any special flags]

[Add any project-specific rules the model should follow:]
- [Rule 1]
- [Rule 2]

## Efficiency Guidelines
- READ files in full unless they exceed 1000 lines.
- Use parallel tool calls to read multiple files in one turn when possible.
- Write findings incrementally with append_file — do not accumulate large outputs in context.
- Do not re-read output files to verify — trust the tool result confirmation.
- Move to the next step immediately after each action completes.
- Prefer creating a file once with full content over multiple small appends when the content is ready.
