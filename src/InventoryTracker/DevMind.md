# InventoryTracker — Project Context v1.0

## Project
- **Product**: InventoryTracker v1.0
- **Company**: Not specified (unknown)
- **Platform**: C#, Console, .NET 8.0
- **Solution**: InventoryTracker.sln

## Context
InventoryTracker is a product inventory management system that tracks products, stock levels, categories, and prices using an SQLite database. It provides functionality for adding/updating products, searching inventory, generating reports, exporting data to CSV/JSON, sending email notifications for low stock alerts, and performing data cleanup operations. The application is designed for internal business use to manage inventory tracking and reporting.

**Trust Model**: This is an internal business application where all data operations are performed by authorized users. The application does not handle untrusted external input in its normal operation, though it contains SQL injection vulnerabilities that demonstrate how user input could be exploited if not properly validated.

## Architecture

The application follows a simple layered architecture with an entry point orchestrating service interactions:

- **Entry point**: `Program.cs` — Initializes all services, seeds sample data, demonstrates typical workflows (product operations, search, reporting, concurrent processing, cleanup). Contains static mutable state (`ActivityLog`, `RequestCount`) shared across threads without synchronization.

- **Data layer**: `DatabaseService.cs` — Manages SQLite database connections and operations. Implements `IDisposable` for connection cleanup. Provides methods for product CRUD operations, search, audit logging, and file imports. Contains a static `HttpClient` field (potential resource leak). Uses `Microsoft.Data.Sqlite` for database access.

- **Inventory domain**: `InventoryService.cs` — Business logic for inventory operations including adding products, updating stock levels, calculating inventory value, and cache management. Maintains an in-memory stock cache (`_stockCache`) with refresh logic. Contains duplicate methods (`FindProduct`/`GetProductByName`) and fire-and-forget async patterns (`async void OnStockChanged`).

- **Configuration**: `ConfigService.cs` — Loads/saves application configuration from `appsettings.json` using Newtonsoft.Json. Caches configuration in static field. Contains hardcoded credentials (SMTP password, API key) directly in the `AppConfig` class defaults. Silently swallows exceptions during config loading.

- **Reporting**: `ReportService.cs` — Generates inventory reports in multiple formats (InventoryReport object, text, HTML). Calculates total inventory value and category breakdowns. Uses `DatabaseService` to retrieve product data.

- **Export**: `ExportService.cs` — Exports inventory data to CSV and JSON files. Contains path traversal vulnerability (no path validation), file handle leaks (StreamWriter not disposed), and missing CSV escaping. Has dead code methods (`ExportToExcel`, `ExportToRemoteAsync`, `GenerateCsvString`).

- **Notifications**: `NotificationService.cs` — Sends email notifications for low stock alerts and startup events. Uses SMTP configuration from `AppConfig`. Contains fire-and-forget async patterns (`async void SendStartupNotificationAsync`) and duplicate message formatting methods.

- **Caching**: `CacheService.cs` — In-memory caching layer with TTL-based expiration. Uses `Dictionary<string, CacheEntry>` with a simple lock for thread safety. Contains unbounded memory growth (no max size), inconsistent lock usage (`Count` property not thread-safe), and dead code (`EvictExpired`, `GetStats`, `PurgeStale`).

- **Data cleanup**: `DataCleanupService.cs` — Performs maintenance operations including purging old records and archiving inactive products. Contains timer that is never disposed, unhandled exceptions in timer callbacks, and manual `GC.Collect()` calls.

**Data Flow**:
1. `Program.Main()` orchestrates the application lifecycle
2. `ConfigService.Load()` retrieves configuration (with hardcoded defaults)
3. `DatabaseService.Initialize()` creates database tables
4. Services interact through constructor injection (e.g., `InventoryService` receives `DatabaseService`)
5. Data flows from SQLite → `DatabaseService` → domain services → output (console, files, notifications)

**Build Pipeline**: Standard .NET 8.0 SDK-style project built with `dotnet build`.

## Key Patterns

- **Error handling**: Inconsistent. Many methods lack try-catch blocks entirely. `ConfigService.Load()` swallows all exceptions silently. Timer callbacks and async void methods have no error handling, which can crash the process.

- **Async/await**: Mixed usage. Most data operations are async, but some methods use `async void` (event handlers only pattern, but misused). Fire-and-forget patterns exist (`_ = notifier.SendStartupNotificationAsync()`).

- **Threading**: Uses `Task.Run()` for parallel work but accesses shared static state (`Program.ActivityLog`, `Program.RequestCount`) without synchronization. `CacheService` uses `lock` but inconsistently (e.g., `Count` property reads outside lock).

- **Resource management**: Inconsistent. `DatabaseService` implements `IDisposable` but is never disposed in `Program.cs`. `StreamWriter` in `ExportService` is flushed but not disposed. Static `HttpClient` field never cleaned up.

- **Configuration**: JSON-based configuration with hardcoded defaults. Credentials (SMTP password, API key) are embedded directly in source code as default values.

- **Validation**: Minimal to none. User input is used directly in SQL queries (SQL injection vulnerability). File paths are not validated (path traversal). CSV output has no escaping.

- **Caching**: Simple in-memory cache with TTL. No size limits. Dead code for cache maintenance (`EvictExpired`, `PurgeStale` never called).

- **Logging**: No formal logging infrastructure. Uses `Console.WriteLine` and static `Program.ActivityLog` list for activity tracking.

- **Dead code**: Significant amount of commented "never called" methods across multiple services (`CacheService.EvictExpired`, `CacheService.GetStats`, `CacheService.PurgeStale`, `ConfigService.Reset`, `ConfigService.LoadFromPath`, `DataCleanupService.ScheduleCleanup`, `DataCleanupService.ArchiveProducts`, `DataCleanupService.CompactAndOptimizeAsync`, `ExportService.ExportToExcel`, `ExportService.ExportToRemoteAsync`).

## File Summary

| File | Lines | Purpose |
|------|-------|---------|
| `src/InventoryTracker/Program.cs` | 68 | Application entry point, orchestrates services and demonstrates workflows |
| `src/InventoryTracker/Data/DatabaseService.cs` | 213 | SQLite database access, product CRUD operations, search, audit logging |
| `src/InventoryTracker/Services/CacheService.cs` | 125 | In-memory caching layer with TTL expiration |
| `src/InventoryTracker/Services/ConfigService.cs` | 74 | Configuration loading/saving from JSON, contains hardcoded credentials |
| `src/InventoryTracker/Services/DataCleanupService.cs` | 76 | Data maintenance, purging old records, archiving |
| `src/InventoryTracker/Services/ExportService.cs` | 78 | CSV and JSON export functionality |
| `src/InventoryTracker/Services/InventoryService.cs` | 136 | Inventory business logic, stock management, cache invalidation |
| `src/InventoryTracker/Services/NotificationService.cs` | 99 | Email notifications for low stock alerts |
| `src/InventoryTracker/Services/ReportService.cs` | 99 | Report generation in multiple formats |

## Known Issues

The codebase contains numerous documented issues in comments:

### Security Issues
- **SQL Injection**: `DatabaseService.SearchProducts()` concatenates user input directly into SQL queries
- **Hardcoded Credentials**: `AppConfig` contains plaintext SMTP password (`P@ssw0rd123!`) and API key (`sk-proj-abc123def456ghi789`)
- **Path Traversal**: `ExportService` and `DataCleanupService` accept file paths without validation
- **Missing CSV Escaping**: Product names with commas/quotes will corrupt CSV output

### Thread Safety Issues
- **Unsynchronized Static State**: `Program.ActivityLog` and `Program.RequestCount` accessed concurrently without locks
- **Inconsistent Locking**: `CacheService.Count` property reads outside lock
- **Race Conditions**: Cache operations can have race conditions between read and write

### Resource Management Issues
- **File Handle Leaks**: `StreamWriter` in `ExportService.ExportToCsv()` not disposed
- **HttpClient Misuse**: Static `HttpClient` in `DatabaseService` not properly managed
- **Timer Not Disposed**: `DataCleanupService._cleanupTimer` never disposed
- **Database Not Disposed**: `DatabaseService` implements `IDisposable` but never disposed in `Program`

### Code Quality Issues
- **Dead Code**: Multiple methods marked as "never called" across services
- **Fire-and-Forget Async**: `async void` methods and ignored Task results
- **Magic Numbers**: Hardcoded values (TTL defaults, max rows, delays)
- **Duplicate Methods**: `InventoryService.FindProduct`/`GetProductByName`, `ExportService.GenerateCsvString` duplicates CSV logic
- **Manual GC Calls**: `DataCleanupService.CompactAndOptimizeAsync()` calls `GC.Collect()`
- **Exception Swallowing**: `ConfigService.Load()` catches all exceptions silently

### Architectural Issues
- **No Max Cache Size**: `CacheService` has unbounded memory growth potential
- **DateTime.Now Usage**: Non-monotonic time for expiration checks (DST issues)
- **Side Effects in Getters**: `CacheService.Get()` removes expired entries during read
- **Audit Log Deletion**: `DataCleanupService` purges audit records (should be immutable)

## Dependencies

### NuGet Packages
- `Microsoft.Data.Sqlite` v8.0.0 — SQLite database driver
- `Newtonsoft.Json` v13.0.3 — JSON serialization/deserialization
- `System.Drawing.Common` v8.0.0 — Graphics functionality (not actively used in current code)

### External Tools
- None discovered at runtime
- SQLite is embedded (no external process required)

### Third-Party SDKs
- No third-party SDKs are used for core inventory management functionality
- Newtonsoft.Json is used for configuration and export serialization

## Coding Standards

- **Language version**: C# 12.0 (inferred from .NET 8.0 target)
- **Nullable reference types**: Enabled (`<Nullable>enable</Nullable>`)
- **Implicit usings**: Enabled (`<ImplicitUsings>enable</ImplicitUsings>`)
- **Naming**: PascalCase for public members, `_camelCase` for private fields
- **Error handling**: Inconsistent — many methods lack try-catch, some swallow exceptions silently
- **Thread model**: Mixed synchronous/asynchronous; `Task.Run()` for parallel work; no proper synchronization for shared state
- **Build**: `dotnet build` or `dotnet run` for execution
- **File organization**: Services in `Services/` folder, data access in `Data/` folder
- **Comments**: File headers include version comments (`// File: X.cs v1.0`); inline comments document known issues
- **Async pattern**: Primarily `async Task` but with problematic `async void` usage for fire-and-forget

### Project-Specific Rules Observed
- Services are instantiated in `Program.Main()` and passed via constructor injection
- Static singleton pattern used for `ConfigService`
- All services are in the `InventoryTracker.Services` namespace (except `DatabaseService` in `InventoryTracker.Data`)
- No unit tests present in the solution

## Efficiency Guidelines
- READ files in full unless they exceed 1000 lines.
- Use parallel tool calls to read multiple files in one turn when possible.
- Write findings incrementally with append_file — do not accumulate large outputs in context.
- Do not re-read output files to verify — trust the tool result confirmation.
- Move to the next step immediately after each action completes.
- Prefer creating a file once with full content over multiple small appends when the content is ready.