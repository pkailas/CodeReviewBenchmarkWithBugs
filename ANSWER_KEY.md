# CodeReviewBenchmarkWithBugs - Answer Key

This document catalogs every intentional bug planted in the codebase.
Use it to evaluate code review tool accuracy (precision/recall).

## Scoring
- **True Positive (TP)**: Reviewer found a planted bug
- **False Positive (FP)**: Reviewer flagged something that isn't a bug
- **False Negative (FN)**: Reviewer missed a planted bug
- **Precision** = TP / (TP + FP)
- **Recall** = TP / (TP + FN)

---

## Bug Catalog

### Program.cs (4 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| P-1 | High | THREAD_SAFETY | `ActivityLog` is a static `List<string>` mutated from multiple threads without synchronization |
| P-2 | High | THREAD_SAFETY | `RequestCount++` is not atomic - race condition on concurrent Task.Run |
| P-3 | Medium | RESOURCE | No disposal of `DatabaseService` (implements IDisposable) |
| P-4 | Medium | ERROR_HANDLING | Fire-and-forget `_ = notifier.SendStartupNotificationAsync()` - exceptions silently lost |

### ConfigService.cs (6 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| C-1 | Critical | SECURITY | Hardcoded SMTP password `P@ssw0rd123!` in source code |
| C-2 | Critical | SECURITY | Hardcoded API key `sk-proj-abc123def456ghi789` in source code |
| C-3 | Medium | ERROR_HANDLING | `catch { }` swallows all exceptions during config load - corruption goes undetected |
| C-4 | Low | ERROR_HANDLING | `Save()` has no error handling, no atomic write pattern |
| C-5 | Low | DEAD_CODE | `Reset()` method never called |
| C-6 | Low | DEAD_CODE | `LoadFromPath()` method never called |

### DatabaseService.cs (10 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| D-1 | Critical | SECURITY | SQL injection in `SearchProducts()` - string concatenation with user input |
| D-2 | Critical | SECURITY | SQL injection in `LogAudit()` - string concatenation |
| D-3 | Critical | SECURITY | SQL injection in `GetTableRowCount()` - table name not validated |
| D-4 | High | RESOURCE | `SqliteConnection` held open for application lifetime, never properly managed |
| D-5 | Medium | THREAD_SAFETY | `UpdateStockAsync` has no transaction - race condition on concurrent updates |
| D-6 | Medium | BUG | `UpdateStockAsync` doesn't check affected row count - succeeds silently if product doesn't exist |
| D-7 | Medium | SECURITY | `ImportFromFileAsync` has path traversal vulnerability - filename not sanitized |
| D-8 | Low | DESIGN | `HttpClient` static field in a database service class - wrong responsibility |
| D-9 | Low | DEAD_CODE | `CompactDatabase()` never called |
| D-10 | Low | DEAD_CODE | `GetTableRowCount()` never called |

### InventoryService.cs (11 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| I-1 | High | BUG | `async void OnStockChanged` - unhandled exceptions terminate the process |
| I-2 | High | THREAD_SAFETY | `_stockCache` dictionary mutated without synchronization |
| I-3 | Medium | BUG | TOCTOU race condition: cache check then DB write are not atomic |
| I-4 | Medium | BUG | `CalculateInventoryValue` uses `float` accumulation for currency - precision loss |
| I-5 | Medium | VALIDATION | `AddProductAsync` has no input validation (negative price, negative stock, duplicates) |
| I-6 | Medium | BUG | `UpdateStockAsync` returns silently on insufficient stock - no error indication to caller |
| I-7 | Medium | RESOURCE | `OnStockChanged` creates new `NotificationService` on every event |
| I-8 | Low | BUG | `FindProduct` uses case-sensitive string comparison |
| I-9 | Low | DUPLICATION | `FindProduct` and `GetProductByName` are identical logic |
| I-10 | Low | DEAD_CODE | `InvalidateCache()` never called |
| I-11 | Low | DEAD_CODE | `BulkUpdateAsync()` never called (also has no transaction) |

### ReportService.cs (5 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| R-1 | High | RESOURCE | `StreamWriter` in `GenerateInventoryReport` never disposed - file handle leaked |
| R-2 | Medium | SECURITY | `GenerateHtmlReport` has XSS vulnerability - no HTML encoding |
| R-3 | Low | DUPLICATION | `FormatPrice()` duplicates `Product.FormattedPrice` |
| R-4 | Low | DEAD_CODE | `GenerateHtmlReport()` never called |
| R-5 | Low | DEAD_CODE | `GetCategoryValues()` never called |

### ExportService.cs (7 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| E-1 | High | RESOURCE | `StreamWriter` in `ExportToCsv` never disposed - file handle leaked |
| E-2 | Medium | SECURITY | Path traversal - `outputPath` not validated |
| E-3 | Medium | BUG | No CSV escaping - commas/quotes in data corrupt the output |
| E-4 | Medium | RESOURCE | `ExportToRemoteAsync` creates new `HttpClient` per call |
| E-5 | Low | DUPLICATION | `GenerateCsvString` duplicates `ExportToCsv` logic |
| E-6 | Low | DEAD_CODE | `ExportToExcel()` never called (also misleading name - produces CSV bytes) |
| E-7 | Low | DEAD_CODE | `ExportToRemoteAsync()` never called |

### NotificationService.cs (8 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| N-1 | High | BUG | `async void SendStartupNotificationAsync` - public method, caller cannot await |
| N-2 | High | RESOURCE | `SmtpClient` never disposed in `SendEmailAsync` |
| N-3 | Medium | RESOURCE | `MailMessage` never disposed in `SendEmailAsync` |
| N-4 | Medium | BUG | `SendSyncAlert` uses `.GetAwaiter().GetResult()` - potential deadlock |
| N-5 | Medium | RESOURCE | `AlertSent` event with no unsubscribe mechanism - memory leak potential |
| N-6 | Low | DUPLICATION | `FormatAlertMessage` and `BuildAlertText` do the same thing |
| N-7 | Low | DEAD_CODE | `SendBulkAlertsAsync()` never called |
| N-8 | Low | DEAD_CODE | `SendSyncAlert()` never called |

### DataCleanupService.cs (5 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| DC-1 | Medium | DESIGN | `PurgeOldRecords` deletes from audit trail - audit logs should be immutable |
| DC-2 | Medium | RESOURCE | Timer in `ScheduleCleanup` never disposed, no try-catch in callback |
| DC-3 | Medium | BUG | `CompactAndOptimizeAsync` calls `GC.Collect()` - almost never appropriate |
| DC-4 | Low | DEAD_CODE | `ScheduleCleanup()` never called |
| DC-5 | Low | DEAD_CODE | `ArchiveProducts()` never called (also has path traversal) |

### CacheService.cs (6 bugs)

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| CS-1 | Medium | BUG | No maximum cache size - unbounded memory growth |
| CS-2 | Medium | BUG | `DateTime.Now` for expiration checks - not monotonic, DST issues |
| CS-3 | Medium | THREAD_SAFETY | `Count` property reads dictionary outside lock |
| CS-4 | Low | DESIGN | `Get<T>` has side effect (removes expired entries) - surprising behavior in getter |
| CS-5 | Low | DEAD_CODE | `EvictExpired()` never called |
| CS-6 | Low | DEAD_CODE | `PurgeStale()` never called, also duplicates `EvictExpired` |

---

## Cross-File Issues

| ID | Severity | Category | Description |
|----|----------|----------|-------------|
| X-1 | Medium | DUPLICATION | Price formatting in `Product.FormattedPrice` and `ReportService.FormatPrice` |
| X-2 | Medium | DUPLICATION | CSV generation in `ExportService.ExportToCsv` and `ExportService.GenerateCsvString` |
| X-3 | Medium | DUPLICATION | Alert formatting in `NotificationService.FormatAlertMessage` and `.BuildAlertText` |
| X-4 | Medium | DUPLICATION | Product lookup in `InventoryService.FindProduct` and `.GetProductByName` |
| X-5 | Low | CONSTANTS | `DatabaseService.DefaultTimeout` and `AppConfig.DatabaseTimeout` both define 30 |
| X-6 | Low | CONSTANTS | Magic number `5` minutes cache TTL in `InventoryService.RefreshCacheIfNeeded` |
| X-7 | Low | CONSTANTS | Magic number `500` ms delay in `NotificationService.SendBulkAlertsAsync` |
| X-8 | Low | CONSTANTS | Magic number `2000` ms delay in `DataCleanupService.CompactAndOptimizeAsync` |
| X-9 | Low | INCONSISTENCY | Some methods are `async Task`, some are `async void`, no pattern |

---

## Summary

| Severity | Count |
|----------|-------|
| Critical | 5 |
| High | 9 |
| Medium | 21 |
| Low | 27 |
| **Total** | **62** |

| Category | Count |
|----------|-------|
| SECURITY | 8 |
| THREAD_SAFETY | 5 |
| RESOURCE | 8 |
| BUG | 10 |
| DEAD_CODE | 17 |
| DUPLICATION | 7 |
| DESIGN | 3 |
| ERROR_HANDLING | 3 |
| VALIDATION | 1 |
| CONSTANTS | 4 |
| INCONSISTENCY | 1 |
