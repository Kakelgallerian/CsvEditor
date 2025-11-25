namespace CsvEditorApp.Infrastructure.Persistence
{
    using CsvEditorApp.Domain.Entities;
    using CsvEditorApp.Domain.Interfaces;
    using SQLite;
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    public class LocalDbService : ILocalDbService
    {
        private const string DatabaseFilename = "LocalData.db3";
        private SQLiteAsyncConnection? _database;

        private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
        {
            if (_database != null)
            {
                return _database;
            }
            string databasePath = DatabaseFilename;
            _database = new SQLiteAsyncConnection(databasePath, SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
            await InitializeAsync();
            return _database;
        }

        public async Task InitializeAsync()
        {
            if (_database == null)
            {
                var db = await GetDatabaseAsync();
                await db.CreateTableAsync<LocalRecord>();
                await EnsureDataSeededAsync();
            }
        }

        public async Task<IEnumerable<LocalRecord>> GetRecordsByDatasetIdAsync(string datasetId)
        {
            var db = await GetDatabaseAsync();
            string prefix = $"{datasetId}|%";
            return await db.QueryAsync<LocalRecord>(
                "SELECT * FROM LocalRecord WHERE CompositeKey LIKE ?", prefix);
        }

        public async Task SaveRecordAsync(LocalRecord record)
        {
            var db = await GetDatabaseAsync();
            await db.InsertOrReplaceAsync(record);
        }

        public async Task<IEnumerable<string>> GetDistinctDatasetIdsAsync()
        {
            var db = await GetDatabaseAsync();
            var allRecords = await db.Table<LocalRecord>().ToListAsync();
            return allRecords
                .Select(r => r.DatasetId)
                .Distinct()
                .OrderBy(id => id);
        }

        private async Task EnsureDataSeededAsync()
        {
            var db = await GetDatabaseAsync();
            var existingRecords = await db.Table<LocalRecord>().ToListAsync();
            if (existingRecords.Any())
            {
                return;
            }
            var seedRecords = new List<LocalRecord>
            {
                new LocalRecord("SampleDataset1", "1", "{\"Name\":\"Alice\",\"Age\":30}", false, null),
                new LocalRecord("SampleDataset1", "2", "{\"Name\":\"Bob\",\"Age\":25}", false, null),
                new LocalRecord("SampleDataset2", "1", "{\"Product\":\"Widget\",\"Price\":19.99}", false, null)
            };
            foreach (var record in seedRecords)
            {
                await db.InsertAsync(record);
            }
        }

        public async Task BulkInsertRecordsAsync(IEnumerable<LocalRecord> records, IProgress<double>? progress = null, CancellationToken ct = default)
        {
            var db = await GetDatabaseAsync();
            // Run a transaction and insert or replace each record.
            await db.RunInTransactionAsync(conn =>
            {
                int count = 0;
                foreach (var record in records)
                {
                    ct.ThrowIfCancellationRequested();
                    conn.InsertOrReplace(record);
                    count++;
                    // progress for this batch is not per-record; the caller will aggregate total progress
                }
            });

            // Caller will typically report progress; leave fine-grained reporting to caller.
            progress?.Report(0); // noop hint - caller will update based on overall progress
        }

        public async Task<string> ImportDatasetAsync(string fileName, Stream csvContent, IProgress<double>? progress = null, CancellationToken ct = default)
        {
            if (csvContent == null) throw new ArgumentNullException(nameof(csvContent));
            await InitializeAsync();

            // Create dataset id
            var baseId = Path.GetFileNameWithoutExtension(fileName) ?? "ImportedDataset";
            var datasetId = $"{baseId}_{DateTime.UtcNow:yyyyMMddHHmmss}";

            // Prepare to read stream with a StreamReader
            using var reader = new StreamReader(csvContent, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 8192, leaveOpen: true);

            // Attempt to use stream length to compute progress when available
            long? totalBytes = null;
            try
            {
                if (csvContent.CanSeek)
                {
                    totalBytes = csvContent.Length;
                }
            }
            catch
            {
                totalBytes = null;
            }

            // Read header line
            var headerLine = await reader.ReadLineAsync().ConfigureAwait(false);
            if (headerLine == null)
            {
                // empty stream, return dataset id (no records)
                return datasetId;
            }

            ct.ThrowIfCancellationRequested();
            var headers = headerLine.Split(',');
            var records = new List<LocalRecord>();
            const int chunkSize = 100;
            long bytesRead = Encoding.UTF8.GetByteCount(headerLine) + Environment.NewLine.Length;
            int rowIndex = 0;
            var db = await GetDatabaseAsync();

            string? line;
            while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
            {
                ct.ThrowIfCancellationRequested();

                bytesRead += Encoding.UTF8.GetByteCount(line) + Environment.NewLine.Length;

                rowIndex++;
                // Very simple CSV splitting — for robust parsing replace with CsvHelper in future.
                var fields = line.Split(',');
                var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headers.Length; i++)
                {
                    var head = headers[i];
                    var value = i < fields.Length ? fields[i] : string.Empty;
                    dict[head] = value;
                }
                var json = System.Text.Json.JsonSerializer.Serialize(dict);
                var recordId = rowIndex.ToString();
                records.Add(new LocalRecord(datasetId, recordId, json, false, DateTime.UtcNow));

                if (records.Count >= chunkSize)
                {
                    // Bulk insert this chunk
                    await BulkInsertRecordsAsync(records, null, ct).ConfigureAwait(false);
                    records.Clear();

                    // report progress based on bytes read if totalBytes known; otherwise approximate by rows processed
                    if (totalBytes.HasValue && totalBytes.Value > 0)
                    {
                        var pct = (double)bytesRead / totalBytes.Value * 100.0;
                        progress?.Report(Math.Min(100, pct));
                    }
                    else
                    {
                        // best-effort progress: estimate by rows (unknown total so use an increasing value capped to 100 by caller)
                        progress?.Report(0);
                    }
                }
            }

            // Insert remaining records
            if (records.Count > 0)
            {
                await BulkInsertRecordsAsync(records, null, ct).ConfigureAwait(false);
                records.Clear();
                if (totalBytes.HasValue && totalBytes.Value > 0)
                {
                    progress?.Report(100);
                }
                else
                {
                    progress?.Report(100);
                }
            }

            // Ensure database persisted; nothing to return except dataset id
            return datasetId;
        }
    }
}
