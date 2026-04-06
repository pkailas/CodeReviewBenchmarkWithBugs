# DevMind_Builder — Instructions for Generating DevMind.md

## Objective
Read the entire codebase and produce a completed `DevMind.md` file using `DevMind_Template.md` as the structure. Every bracketed placeholder must be replaced with real data from the source code.

## Process

### Step 1 — Read the Template
Read `DevMind_Template.md` from the project root. This defines the output structure.

### Step 2 — Identify All Projects
Read the `.sln` or `.slnx` file to identify all projects in the solution.

### Step 3 — Read Every .csproj / .vbproj
Extract target framework, NuGet packages, project references, and output type from each project file.

### Step 4 — List All Source Files
List every source file in the solution (`.cs`, `.vb`, `.xaml.cs`, etc.).
- **Exclude:** `obj/`, `bin/`, `.claude/`, and any worktree directories.
- Set directory scan depth to 0 (project root and `src/` only — do not recurse into tool-generated duplicates).

### Step 5 — Read Every Source File
- Full read for files under 1,000 lines.
- Outline for files over 1,000 lines.
- Use parallel reads (up to 5 files per turn) to work efficiently.
- **Do NOT stop reading until every source file has been covered.**

### Step 6 — Write DevMind.md
Only after all files have been read, generate the completed `DevMind.md` and save it to the project root. Fill in every section from the template using real data observed in the code.

### Step 7 — Deep Pass on Large Files
After writing DevMind.md, re-read any file over 1,000 lines using targeted range reads. Update the Architecture section with any workflows, pipelines, or state machines discovered in those files that were missed during the outline-only first pass. Do not re-read DevMind.md after patching. Trust the PATCH confirmation and move to the next file or emit DONE. DO NOT BUILD THE PROJECT!

**Read first, write last.**

## Output Requirements

### Project Section
- Product name and version (from AssemblyInfo or .csproj)
- Company name (from AssemblyInfo, copyright headers, or license files)
- UI framework and target framework version (from .csproj)
- Solution file name

### Context Section
- 2-3 sentences describing what the application does, who uses it, and what it integrates with.
- Include a trust model statement describing the relationship between the user and the tool (e.g., "The user is a developer who intentionally configures all behavior — user-authored content is not untrusted input."). Adapt this to the actual product purpose.

### Architecture Section
- Describe entry points, key classes, and how they connect — not just a list of project names.
- Include the build pipeline, data flow, and integration points.

### Key Patterns Section
- Describe recurring patterns actually observed in the code: error handling, configuration loading, COM interop, external tool usage, threading model, validation, etc.

### File Summary Table
- **MUST include EVERY source file** with its actual line count.
- If there are 100+ files, the table has 100+ rows. Do not abbreviate.

### Known Issues Section
- List any TODOs, HACKs, or FIXMEs found in source code comments.
- If none found, state "None identified."

### Dependencies Section
- List all NuGet packages from .csproj files.
- List external tools discovered at runtime (if applicable).
- If the project uses no third-party SDKs for its core function, state that explicitly.

### Coding Standards Section
- Reflect actual patterns observed in the code, not generic best practices.
- Include language version, naming conventions, error handling patterns, threading model, and build commands.

### Efficiency Guidelines
- Copy the Efficiency Guidelines section from the template verbatim.

## Rules
- Use the File Summary table in DevMind.md as the source of truth for which files exist. Do not guess file names based on naming patterns.
- Do not generate DevMind.md until every source file has been read.
- Do not fabricate information. If something cannot be determined from the code, say so.
- Do not invent project names, company names, or framework claims. Extract them from the actual source.
