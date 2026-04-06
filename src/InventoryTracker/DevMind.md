# InventoryTracker — Project Context v1.0

## Project
- **Product**: InventoryTracker v1.0
- **Company**: Not specified in source code
- **Platform**: C#, Console, .NET 8.0
- **Solution**: InventoryTracker.sln

## Context
InventoryTracker is a console-based product inventory management system that allows users to add, update, and query product inventory data. It integrates with SQLite for persistent storage, provides CSV and JSON export capabilities, and sends email notifications for low stock alerts. The user is an administrator who directly configures all behavior through hardcoded settings and JSON configuration files — user-authored content is not untrusted input.

## Architecture
The application follows a simple service-oriented architecture with separation between data access and business logic layers.

- **Entry point**: `Program.cs` — Initializes all services, seeds sample data, performs demo operations including inventory updates, product search, report generation, and concurrent task execution. Contains static mutable state (`ActivityLog`, `RequestCount`) shared across threads.

- **Data layer**: `DatabaseService.cs` (InventoryTracker.Data) — Manages SQLite database connection, provides CRUD operations for products, implements `IDisposable`, includes `Product` class as the domain model. Contains a static `HttpClient` instance for external API calls.

- **Configuration**: `ConfigService.cs` (InventoryTracker.Services) — Loads application settings from `appsettings.json` using Newtonsoft.Json. Contains hardcoded credentials (SMTP, API keys) in `AppConfig` class. Uses static caching pattern with no thread safety.

- **Inventory management**: `InventoryService.cs` (InventoryTracker.Services) — Handles product operations (add, update stock, query). Maintains an in-memory stock cache with no synchronization. Triggers stock change notifications.

- **Reporting**: `ReportService.cs` (InventoryTracker.Services) — Generates inventory reports in multiple formats (data object, text, HTML). Includes `InventoryReport` class with aggregated data.

- **Export**: `ExportService.cs` (InventoryTracker.Services) — Exports reports to CSV and JSON files. Contains duplicated CSV generation logic.

- **Notifications**: `NotificationService.cs` (InventoryTracker.Services) — Sends startup notifications and low-stock alerts via email. Uses fire-and-forget async pattern.

- **Caching**: `CacheService.cs` (InventoryTracker.Services) — Provides in-memory caching with TTL support. Uses lock-based thread safety. Includes `CacheEntry` class.

- **Data maintenance**: `DataCleanupService.cs` (InventoryTracker.Services) — Purges old records and provides archival functionality. Contains timer-based cleanup (unused).

**Data flow**: Program → ConfigService → DatabaseService (initialized) → InventoryService/ReportService/ExportService/NotificationService → DatabaseService queries → Results consumed

## Key Patterns
- **Async/await**: Used throughout for I/O operations (database, file, network). However, fire-and-forget async calls are used in multiple places without error handling.
- **Configuration loading**: JSON-based configuration loaded via Newtonsoft.Json with silent exception swallowing on load failures.
- **Error handling**: Minimal to non-existent. Empty catch blocks, no try-catch around file operations, no validation of inputs.
- **Threading model**: Uses `Task.Run` for concurrent operations but shares static mutable state (`Program.ActivityLog`, `Program.RequestCount`) without synchronization, causing race conditions.
- **Resource disposal**: `DatabaseService` implements `IDisposable` but is never disposed in `Program.Main`. `StreamWriter` created without `using` statement.
- **Caching**: `CacheService` uses lock-based thread safety. `InventoryService` maintains unsynchronized in-memory cache.
- **Dead code**: Multiple methods marked as "never called" including `ConfigService.Reset()`, `ConfigService.LoadFromPath()`, `DataCleanupService.ScheduleCleanup()`, `DataCleanupService.ArchiveProducts()`, `DataCleanupService.CompactAndOptimizeAsync()`, `ExportService.ExportToExcel()`, `ExportService.ExportToRemoteAsync()`.
- **Hardcoded values**: Credentials (SMTP password, API key) hardcoded in `AppConfig`. Magic numbers used throughout (e.g., `MAX_ROWS = 10000`, `2000ms` delay).

## File Summary
| File | Lines | Purpose |
|------|-------|---------|
| `Program.cs` | 68 | Application entry point, initializes services, runs demo operations |
| `Data/DatabaseService.cs` | 213 | SQLite data access layer, Product domain model |
| `Services/CacheService.cs` | 125 | In-memory caching with TTL, CacheEntry class |
| `Services/ConfigService.cs` | 74 | JSON configuration loading, AppConfig class |
| `Services/DataCleanupService.cs` | 76 | Data maintenance, purging old records |
| `Services/ExportService.cs` | 78 | CSV and JSON export functionality |
| `Services/InventoryService.cs` | 136 | Product inventory operations, stock management |
| `Services/NotificationService.cs` | 99 | Email notifications for alerts |
| `Services/ReportService.cs` | 99 | Report generation (text, HTML, data objects), InventoryReport class |

## Known Issues
The following issues are explicitly documented as BUG comments in the source code:

**Security Issues:**
- Hardcoded credentials in source code (SMTP password: `P@ssw0rd123!`, API key: `sk-proj-abc123def456ghi789`)
- SQL injection vulnerability in `SearchProducts` method (demonstrated with attack string in `Program.cs`)
- Path traversal vulnerabilities in export and archive operations
- No CSV escaping in export functionality

**Concurrency Issues:**
- Static mutable state shared across threads without synchronization (`Program.ActivityLog`, `Program.RequestCount`)
- Race conditions in concurrent task execution

**Resource Management Issues:**
- `DatabaseService` not disposed despite implementing `IDisposable`
- `StreamWriter` not disposed in `ExportService.ExportToCsv`
- Timer created but never disposed in `DataCleanupService`

**Error Handling Issues:**
- Exception swallowing in `ConfigService.Load()`
- Fire-and-forget async calls without error handling
- No error handling in file operations
- No try-catch in timer callbacks

**Code Quality Issues:**
- Dead code: `ConfigService.Reset()`, `ConfigService.LoadFromPath()`, `DataCleanupService.ScheduleCleanup()`, `DataCleanupService.ArchiveProducts()`, `DataCleanupService.CompactAndOptimizeAsync()`, `ExportService.ExportToExcel()`, `ExportService.ExportToRemoteAsync()`
- Duplicated CSV generation logic in `ExportService`
- Magic numbers used throughout
- Duplicated timeout configuration (`AppConfig.DatabaseTimeout` vs `DatabaseService.DefaultTimeout`)
- `async void` method `OnStockChanged` in `InventoryService`
- `GC.Collect()` called explicitly in `DataCleanupService`

**Architecture Issues:**
- Audit logs being deleted during cleanup (audit trail should be immutable)
- `DatabaseService.CompactDatabase()` accessed publicly but should be internal
- `CacheService` exists but is never instantiated or used

## Dependencies
**NuGet Packages:**
- `Microsoft.Data.Sqlite` Version 8.0.0 — SQLite database access
- `Newtonsoft.Json` Version 13.0.3 — JSON serialization/deserialization
- `System.Drawing.Common` Version 8.0.0 — Graphics functionality (unused in current code)

**External Tools:**
- None discovered at runtime

## Coding Standards
- **Language version**: C# with .NET 8.0 (latest features available)
- **Nullable reference types**: Enabled (`<Nullable>enable</Nullable>`)
- **Implicit usings**: Enabled (`<ImplicitUsings>enable</ImplicitUsings>`)
- **Naming**: PascalCase for public members and classes, `_camelCase` for private fields
- **Error handling**: Minimal — frequent use of empty catch blocks and no error handling
- **Thread model**: Uses `Task.Run` for parallelism but lacks synchronization for shared state
- **Build**: `dotnet build` or `dotnet run` (SDK-style project)

**Project-specific rules observed:**
- BUG comments used to document known issues throughout codebase
- Version comments in file headers (e.g., `// File: Program.cs v1.0`)
- Services injected via constructor parameters
- Configuration loaded from JSON with fallback to hardcoded defaults

## Efficiency Guidelines
- READ files in full unless they exceed 1000 lines.
- Use parallel tool calls to read multiple files in one turn when possible.
- Write findings incrementally with append_file — do not accumulate large outputs in context.
- Do not re-read output files to verify — trust the tool result confirmation.
- Move to the next step immediately after each action completes.
- Prefer creating a file once with full content over multiple small appends when the content is ready.