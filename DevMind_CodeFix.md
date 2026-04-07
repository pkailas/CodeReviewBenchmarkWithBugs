# DevMind_CodeFix.md
# Instructions for autonomously fixing code review findings.
# Activation: "Read DevMind_CodeFix.md and follow all the instructions in it to fix the findings in CodeReview.md."

## Prerequisites
- A `DevMind.md` file must exist in the project root.
- A `CodeReview.md` file must exist in the project root with findings to fix.

## Process

### Step 1 — Load Context
1. READ `DevMind.md` to understand the project structure, architecture, and coding standards.
2. READ `CodeReview.md` to load all findings.
3. Use SCRATCHPAD to build a fix plan organized by severity: Critical first, then High, Medium, Low.
4. Group findings by file where possible — fix multiple issues in the same file in one pass.

### Step 2 — Fix Critical and High Findings
Work through Critical and High findings in file order:
1. READ the target file (full content, not outline).
2. Apply PATCH for each fix. One PATCH per logical change — do not combine unrelated fixes in a single PATCH.
3. After fixing all Critical and High findings in a file, move to the next file.
4. Do NOT build after every individual fix. Batch fixes per file.

### Step 3 — Build Verification
After all Critical and High findings are fixed:
1. Run `dotnet build` via SHELL to verify the project compiles.
2. If build fails, READ the error output and apply corrective PATCHes.
3. Do not proceed to Medium/Low fixes until the build is green.

### Step 4 — Fix Medium Findings
Work through Medium findings using the same pattern as Step 2:
1. READ the target file.
2. Apply PATCH for each fix.
3. After all Medium findings are fixed, run `dotnet build` via SHELL.
4. Fix any build errors before proceeding.

### Step 5 — Fix Low Findings
Work through Low findings:
1. **Dead code**: DELETE entire methods or use PATCH to remove them. Do not leave stubs.
2. **Style/constants**: Apply PATCH to extract magic numbers, rename, or restructure.
3. **Duplication**: Pick the canonical implementation, PATCH callers to use it, DELETE the duplicate.
4. After all Low findings are fixed, run `dotnet build` via SHELL.
5. Fix any build errors.

### Step 6 — Final Verification
1. Run `dotnet build` one final time.
2. If the build is green, emit DONE.
3. If the build fails, fix errors and re-verify until green.

## Rules

### Patching Rules
- Always READ a file immediately before PATCHing it. Do not PATCH from memory.
- One logical fix per PATCH. Do not combine a security fix with a dead code removal.
- Preserve the existing code style (indentation, naming conventions, bracing).
- When removing dead code, also remove any `using` statements that become unused.
- When extracting constants, place them in the class that owns the concept.
- When fixing resource management, prefer `using` declarations over `using` blocks where the scope is the entire method.

### What NOT to Fix
- Do NOT change the public API surface (method signatures, class names) unless the finding specifically requires it.
- Do NOT refactor architecture. Fix the bug, not the design.
- Do NOT add unit tests. This workflow is fixes only.
- Do NOT add XML documentation. Style findings about missing docs should be skipped unless the fix plan includes them.
- Do NOT fix findings you disagree with. Use SCRATCHPAD to note "SKIP: [ID] — [reason]" and move on.

### Build Rules
- Build after each severity tier (Critical+High, Medium, Low), not after every PATCH.
- If a build fails, fix it before moving to the next tier.
- Use `dotnet build` not `dotnet run` — we verify compilation, not runtime behavior.

### Context Management
- Do not re-read CodeReview.md after the initial load. Work from the fix plan in SCRATCHPAD.
- Do not re-read files you have already patched in the same session unless a build error points to them.
- Do not read the output file (CodeReview.md) to verify your fixes.

### Tracking
- Update SCRATCHPAD after each file is complete with: file name, findings fixed, findings skipped.
- At DONE, the SCRATCHPAD should contain a complete log of what was fixed and what was skipped.

## Output
No output file is created. The fixes are applied directly to the source files via PATCH. The SCRATCHPAD serves as the fix log.
