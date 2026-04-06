# DevMind_CodeReview — Instructions for Code Review

## Objective
Review every source file in this project. Produce a `CodeReview.md` with findings organized by file, a cross-file analysis section, and a summary table sorted by severity.

## Process

### Step 1 — Scan for Source Files
List every source file in the solution.
- **Exclude:** `obj/`, `bin/`, `.claude/`, and any worktree directories.
- Skip: All .md files. Only analyze source code files (.cs, .vb, .xaml.cs, etc.).
- Use the File Summary table in DevMind.md as the source of truth for which files exist. Do not guess file names based on naming patterns.

### Step 2 — Read and Analyze Each File
For each source file:
- Full read for files under 1,000 lines.
- Outline + targeted range reads for files over 1,000 lines.
- Use parallel reads (up to 5 files per turn) for small files.
- After analyzing a file, append findings to `CodeReview.md` immediately, then move to the next file.
- **Do NOT hold multiple files in context.** Analyze one file (or batch of small files), write findings, move on.
- **Do NOT re-read CodeReview.md** to verify your work until all files are complete.

### Step 3 — Deep Pass on Large Files
After the initial pass, re-read any file over 1,000 lines using targeted range reads focused on:
- Complex control flow (state machines, pipelines, multi-step workflows)
- Error handling paths
- Resource acquisition/release patterns
- Threading and concurrency
Append any additional findings to CodeReview.md. Do not re-read CodeReview.md after appending. Trust the append confirmation.

### Step 4 — Cross-File Analysis
After all files are reviewed, append a **CROSS-FILE ANALYSIS** section covering:
- **Duplication:** Methods, helper functions, or logic duplicated across files.
- **Dead code:** Classes, methods, or properties that are never referenced.
- **Constants:** Values defined in multiple places that should be centralized.
- **Inconsistencies:** Naming, patterns, or approaches that differ between files without reason.

### Step 5 — Summary Table
Append a summary table of all findings sorted by severity (Critical → High → Medium → Low) with columns: ID, Severity, Category, File, Description.

End with a **Recommendations Priority** section grouping findings into:
- Immediate Action Required (Critical/High)
- High Priority (Medium)
- Medium Priority (Low)

Then emit DONE.

## Analysis Categories
For each file, analyze for:
- **SECURITY** (SEC-n): Injection, path traversal, credential exposure, missing validation
- **BUGS** (BUG-n): Logic errors, null reference risks, off-by-one, race conditions
- **RESOURCE MANAGEMENT** (RES-n): Undisposed handles, leaked connections, missing finally blocks
- **DEAD CODE** (DC-n): Unreachable code, unused methods/fields/classes
- **THREAD SAFETY** (TS-n): Shared mutable state, missing locks, async void misuse
- **CODE STYLE** (STYLE-n): Naming violations, magic numbers, missing documentation on public APIs
- **DUPLICATION** (DUPE-n): Copy-pasted logic that should be shared (cross-file analysis only)
- **CONSTANTS** (CONST-n): Duplicated literal values (cross-file analysis only)

## Finding Format
For each finding:
```
**[ID]** (Severity: Critical/High/Medium/Low)
- **Location:** File.cs, line N
- **Code:** `the problematic code`
- **Issue:** Why this is a problem.
- **Recommendation:** How to fix it.
```

## Rules
- Finding IDs are globally unique and continue numbering across files (SEC-1, SEC-2, BUG-1, BUG-2, etc.).
- Refer to DevMind.md Context and Trust Model sections before flagging security findings. If the product is a developer/admin tool where user-authored content is intentional (scripts, executables, registry entries, file paths), do not flag user input as injection vulnerabilities.
- Do not flag `async void` event handlers as issues — this is the correct pattern for UI event handlers.
- Do not flag bare `catch {}` blocks if the code comment explains the intent (e.g., "skip keys we don't have permission for").
- Do not build, compile, or test the project. This task is analysis only.
- Do not re-read output files to verify. Trust the tool result confirmation.
- Emit DONE when complete.
