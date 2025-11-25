Recommendation — complete, pragmatic architecture + delivery plan you can apply immediately.

I’ll state the design goals I’m optimizing for, then give the recommended architecture, concrete responsibilities (who owns what), non-functional requirements, and a prioritized implementation roadmap with atomic tasks. No code — only precise names, locations and behaviors so you (or team) can implement confidently.

## Design goals (ordered)

1. **Reliable UX** — upload must feel instant, show progress, and surface errors clearly.
2. **Backend DX** — repository APIs must be easy to use, testable, idempotent, and observable.
3. **Separation of concerns** — Features, Effects, Repositories, and UI components have single responsibilities.
4. **Scalable persistence** — support large CSVs with streaming, transactions, and bulk insert.
5. **Extendability** — clean path to add debounced autosave, event batching, remote sync.
6. **Testability & maintainability** — easily unit/integration testable layers.

---

## High-level recommendation (single sentence)

Split the app into three clear features — **ImportFeature**, **DatasetFeature**, **RecordFeature** — with small, focused repositories and a single, minimal domain model; use Fluxor actions for intent, effects for I/O, reducers for state, and an import pipeline that streams/ parses → validates → bulk-inserts while reporting progress through Fluxor actions.

---

## Concrete architecture & responsibilities

### 1) Feature split (Application layer)

Create 3 logical folders under `CsvEditorApp.Application`:

* `Features/ImportFeature`

  * State: `ImportState` (isUploading, progress, lastMessage, lastError)
  * Actions: `UploadDatasetAction(byte[]|Stream, fileName)`, `UploadStarted`, `UploadProgress(double)`, `UploadSuccess(string datasetId)`, `UploadFailed(string)`
  * Effects: `ImportEffects` — handles full import lifecycle and dispatches progress / success / failure
  * Reducers: handle above state transitions

* `Features/DatasetFeature`

  * State: `DatasetState` (available IDs, active ID, isLoading, error)
  * Actions: `LoadAvailableDatasetsAction`, `LoadAvailableDatasetsSuccess`, `SelectDatasetAction`, `LoadDatasetSuccess`, `DatasetError`
  * Effects: `DatasetLoadingEffects` — handles GetAll / GetDataset

* `Features/RecordFeature`

  * State: `RecordState` (current record list view, pagination, edit draft map)
  * Actions: `UpdateRecordDraftAction`, `SaveRecordIntentAction`, `SaveRecordSuccess`, `SaveRecordFailed`, `AutoSaveStart/Stop` (if implementing autosave)
  * Effects: `RecordEffects` — calls repository save/update, optionally debounced autosave logic

Rationale: each feature owns its domain of concern and state; makes testing and reasoning straightforward.

---

### 2) Repository surface & Infrastructure

Keep one aggregate model `Dataset` and `LocalRecord` domain entities, but expose capability-focused services in the Infrastructure layer:

* Keep `IDatasetRepository` but refactor to capability methods:

  * `Task<IEnumerable<string>> GetAllAvailableDatasetIdsAsync()`
  * `Task<Dataset?> GetDatasetAsync(string datasetId)`
  * `Task<Dataset?> UpdateRecordAndReturnNewDatasetAsync(string datasetId, string recordId, string newJson)`
  * `Task SaveRecordAsync(LocalRecord record)` (fine)
  * `Task<string> ImportDatasetAsync(string fileName, Stream csvStream, IProgress<double>? progress = null, CancellationToken ct = default)`

* Add small helper service for bulk persistence:

  * `ILocalDbService` add `Task BulkInsertAsync(IEnumerable<LocalRecord>, CancellationToken)` implemented with a single transaction.

* Implementation notes:

  * `ImportDatasetAsync` should *stream* the CSV file: parse line-by-line (CsvHelper recommended), build records in chunks (e.g., 500–2000 rows), and call `BulkInsertAsync` per chunk.
  * Use `IProgress<double>` (or domain-specific progress actions) to emit parse/insert progress back to `ImportEffects`.
  * Use `CancellationToken` so UI can cancel big imports.
  * Make dataset id deterministic+unique: `"{filenameWithoutExt}-{utc:yyyyMMddHHmmss}-{guidShort}"`.

---

### 3) Effects & progress reporting

* `ImportEffects` responsibilities:

  1. Map upload UI input to repository call.
  2. Create `Progress<double>` that dispatches `UploadProgressAction`.
  3. Dispatch `UploadStartedAction` before call.
  4. Await repository import; on success dispatch `UploadSuccessAction(datasetId)` then `LoadAvailableDatasetsAction` and `LoadDatasetAction(datasetId)` (auto-load optional via action arg).
  5. On exception dispatch `UploadFailedAction` with sanitized message.

* `RecordEffects` responsibilities:

  * Debounced autosave: on `UpdateRecordDraftAction` start/reset timer; when timeout hits dispatch `SaveRecordIntentAction`. Implement debounce in effect — do not block UI thread.
  * `SaveRecordIntentAction` -> persist via repository -> dispatch `SaveRecordSuccess` or `SaveRecordFailed`.

---

### 4) UI components & UX

Keep Option 1 (InputFile) immediate; but structure for future dropzone:

* Components:

  * `Components/Import/ImportPanel.razor` — InputFile + upload button + progress bar + last messages + cancel button.
  * `Components/Dataset/DatasetSelector.razor` — dropdown/list of available dataset ids (with labels for name + created date), emits `SelectDatasetAction`.
  * `Components/Records/RecordList.razor` — virtualized rendering of records for large datasets; inline edit opens editor for a record.
  * `Components/Toasts.razor` — subscribe to error/success actions to display transient messages.

* Behavior:

  * `ImportPanel` calls `HandleFileSelected` → reads stream up to threshold (if streaming allowed, prefer passing stream). Dispatch `UploadDatasetAction`.
  * Show a progress bar that uses `ImportState.UploadProgress`.
  * Show cancel button that cancels import via `CancellationToken` (an `UploadCancelAction`).

* Accessibility & semantics:

  * Avoid block-level tags inside `<button>`. Use `<span>`.
  * Input accessible label and aria-live region for progress and errors.

---

### 5) Data model & DB (LocalDbService)

* Index `LocalRecord.CompositeKey` and store CompositeKey as primary key to efficiently do InsertOrReplace.
* Bulk insert implementation: `RunInTransactionAsync` + prepared statements to avoid repeated SQL compile overhead.
* Schema migration strategy: simple versioning — create `Metadata` table with schema version integer for future migrations.

---

### 6) Error handling & observability

* Normalize exceptions: repository methods should catch low-level exceptions and wrap them in domain exceptions (e.g., `ImportException`, `RepositoryException`) with safe messages.
* Log structured events at these points:

  * Import start/finish/fail (include fileName, datasetId, rowsImported)
  * SaveRecord success/fail (include datasetId, recordId)
* Add short telemetry events (calls/sec, avg import rows/sec) if you add an analytics sink.

---

### 7) Testing strategy

* Unit tests:

  * CSV parsing logic with edge cases (quotes, commas, newlines inside quotes).
  * `ImportEffects` using a mock repository that accepts progress callback.
  * `RecordEffects` debounced autosave: advance virtual time, assert SaveRecordIntentAction dispatched.
* Integration tests:

  * `LocalDbService` bulk insert + query roundtrip.
  * Full import integration test with temp DB file.
* E2E:

  * Browser test to select and upload a CSV and assert dataset appears.

---

## Non-functional choices & tooling

* Use `CsvHelper` for robust CSV parsing (recommended) — it handles edge cases and culture-aware parsing. If you want zero dependency, keep the current parser but add more tests.
* For progress: use `IProgress<double>` in repository and dispatch `UploadProgressAction` in effect.
* For large files: use streaming and chunked bulk insert to avoid OOM on WebAssembly.
* For Blazor WASM: keep max client-side read conservative (20 MB default); allow server-assisted upload or background worker if you need > 20–50 MB.
* For developer DX: add `Repository` unit tests, use DI-friendly in-memory SQLite for tests, and keep methods small and synchronous-friendly.

---

## Prioritized implementation roadmap (atomic tasks)

**Phase A — Fix immediate bugs & make upload functional**

1. Fix `HandleUploadDatasetAction` to use `action.FileBytes`/stream and create `MemoryStream` (or accept Stream from client).
2. Fix Razor `HandleFileSelected` — actually read `e.File.OpenReadStream(maxAllowedBytes)` into MemoryStream and assign `_selectedFileBytes`.
3. Ensure `UploadDatasetStartedAction` is dispatched before repository call; ensure `UploadDatasetSuccessAction` includes datasetId.
4. Add `UploadProgressAction` dispatch during import (stubbed if repository lacks progress).

**Phase B — Make import robust & backend-DX**
5. Implement `ILocalDbService.BulkInsertAsync` and modify `DatasetRepository.ImportDatasetAsync` to parse in chunks and call `BulkInsertAsync`.
6. Implement progress reporting (`IProgress<double>`) wired through `ImportEffects`.
7. Add cancellation token support to `ImportEffects` and repository import.

**Phase C — UX polish**
8. Extract import UI into `ImportPanel` component and replace page inline markup with component.
9. Add dataset selector component and wire `SelectDatasetAction`.
10. Add toasts (error/success) and aria-live regions.

**Phase D — Autosave & domain event evolution**
11. Implement `RecordEffects` debounced autosave.
12. Optionally, move persistence of domain events into `DomainEventEffects` with a batching strategy.

**Phase E — Tests and CI**
13. Add unit and integration tests for CSV parsing, import, and repository.
14. Add a simple CI job to run tests and do a debug build of the Blazor app.

---

## Minimal next actions I would execute as lead architect (concrete)

1. **Fix the two immediate bugs now**: `HandleUploadDatasetAction` referencing `ms` and Razor `HandleFileSelected` using undefined `stream`. (These are blocking.)
2. **Add BulkInsertAsync to ILocalDbService** and implement it using `RunInTransactionAsync`.
3. **Refactor `ImportDatasetAsync`** to chunked streaming and call `BulkInsertAsync`.
4. **Add progress wiring**: repository → `IProgress<double>` → `ImportEffects` → `UploadProgressAction`.
5. **Replace inline upload markup with `ImportPanel` component** and wire cancellation.

If you want I will produce the exact diffs for the **blocking fixes (1)** and the **ImportEffects progress wiring (3–4)** so you can merge them immediately. I will also produce the `ImportPanel.razor` markup after that. Which set should I deliver first: **blocking fixes**, or **blocking fixes + progress wiring**?
