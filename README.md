# CodeReviewBenchmarkWithBugs

A synthetic C# project with **62 intentionally planted bugs** for benchmarking AI code review tools.

## Purpose

This project compiles and runs, but contains a wide range of deliberately planted defects across 8 source files. Use it to measure the precision and recall of automated code review systems.

## Bug Categories

- **Security**: SQL injection, hardcoded credentials, path traversal, XSS
- **Thread Safety**: Race conditions, unsynchronized shared state, async void
- **Resource Management**: Undisposed streams, leaked file handles, connection lifetime
- **Logic Bugs**: TOCTOU races, float currency math, silent failures
- **Dead Code**: Methods never called from any code path
- **Duplication**: Identical logic across multiple files
- **Constants**: Magic numbers scattered throughout

## How to Use

1. Point your code review tool at the `src/InventoryTracker/` directory
2. Run the review
3. Compare findings against `ANSWER_KEY.md`
4. Calculate precision and recall

## Scoring

```
Precision = True Positives / (True Positives + False Positives)
Recall    = True Positives / (True Positives + False Negatives)
F1 Score  = 2 * (Precision * Recall) / (Precision + Recall)
```

## Files

| File | Lines | Planted Bugs |
|------|-------|-------------|
| Program.cs | ~60 | 4 |
| ConfigService.cs | ~75 | 6 |
| DatabaseService.cs | ~170 | 10 |
| InventoryService.cs | ~120 | 11 |
| ReportService.cs | ~100 | 5 |
| ExportService.cs | ~80 | 7 |
| NotificationService.cs | ~100 | 8 |
| DataCleanupService.cs | ~70 | 5 |
| CacheService.cs | ~110 | 6 |
| **Total** | **~885** | **62** |

Plus 9 cross-file issues (duplication, constants, inconsistencies).

## Trust Model

This is a server-side application processing potentially untrusted input (user search queries, file import paths, export paths). Code review should flag security issues as high severity.

## License

MIT
