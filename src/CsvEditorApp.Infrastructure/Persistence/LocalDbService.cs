namespace CsvEditorApp.Infrastructure.Persistence
{
    using CsvEditorApp.Domain.Entities;
    using CsvEditorApp.Domain.Interfaces;
    using CsvHelper;
    using CsvHelper.Configuration;
    using SQLite;
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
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
            return await db.QueryAsync<LocalRecord>("SELECT * FROM LocalRecord WHERE CompositeKey LIKE ?", prefix);
        }

        public async Task SaveRecordAsync(LocalRecord record)
        {
            var db = await GetDatabaseAsync();
            await db.InsertOrReplaceAsync(record);
        }

        public async Task DeleteRecordAsync(LocalRecord record)
        {
            var db = await GetDatabaseAsync();
            await db.DeleteAsync(record);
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
            await db.RunInTransactionAsync(conn =>
            {
                foreach (var record in records)
                {
                    ct.ThrowIfCancellationRequested();
                    conn.InsertOrReplace(record);
                }
            });

            progress?.Report(0);
        }

        public async Task<string> ImportDatasetAsync(string fileName, Stream csvContent, IProgress<double>? progress = null, CancellationToken ct = default)
        {
            if (csvContent == null) throw new ArgumentNullException(nameof(csvContent));
            await InitializeAsync();

            // Create dataset id
            var baseId = Path.GetFileNameWithoutExtension(fileName) ?? "ImportedDataset";
            var datasetId = $"{baseId}_{DateTime.UtcNow:yyyyMMddHHmmss}";

            // Attempt to use stream length to compute progress when available
            long? totalBytes = null;
            try
            {
                if (csvContent.CanSeek)
                {
                    totalBytes = csvContent.Length;
                    try { csvContent.Position = 0; } catch { /* ignore */ }
                }
            }
            catch
            {
                totalBytes = null;
            }

            var csvConfig = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                BadDataFound = null,
                MissingFieldFound = null,
                IgnoreBlankLines = true,
                TrimOptions = TrimOptions.Trim
            };

            using var reader = new StreamReader(csvContent, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 8192, leaveOpen: true);
            using var csv = new CsvReader(reader, csvConfig);

            var records = new List<LocalRecord>();
            const int chunkSize = 100;
            int rowIndex = 0;

            try
            {
                if (!await csv.ReadAsync().ConfigureAwait(false))
                {
                    // empty stream
                    return datasetId;
                }

                csv.ReadHeader();
                var headers = csv.HeaderRecord ?? Array.Empty<string>();

                while (await csv.ReadAsync().ConfigureAwait(false))
                {
                    ct.ThrowIfCancellationRequested();
                    rowIndex++;

                    var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    foreach (var h in headers)
                    {
                        // Using GetField with header name is robust; fall back to empty string
                        string? field;
                        try
                        {
                            field = csv.GetField(h);
                        }
                        catch
                        {
                            field = string.Empty;
                        }
                        dict[h] = field;
                    }

                    var json = JsonSerializer.Serialize(dict);
                    var recordId = rowIndex.ToString();
                    records.Add(new LocalRecord(datasetId, recordId, json, false, DateTime.UtcNow));

                    if (records.Count >= chunkSize)
                    {
                        await BulkInsertRecordsAsync(records, null, ct).ConfigureAwait(false);
                        records.Clear();

                        if (csvContent.CanSeek && totalBytes.HasValue && totalBytes.Value > 0)
                        {
                            double pct = Math.Min(100.0, (double)csvContent.Position / (double)totalBytes.Value * 100.0);
                            progress?.Report(pct);
                        }
                        else
                        {
                            progress?.Report(0);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception)
            {
                throw;
            }

            if (records.Count > 0)
            {
                await BulkInsertRecordsAsync(records, null, ct).ConfigureAwait(false);
                records.Clear();
            }

            if (totalBytes.HasValue && totalBytes.Value > 0 && csvContent.CanSeek)
            {
                progress?.Report(Math.Min(100, (double)csvContent.Position / totalBytes.Value * 100.0));
            }
            else
            {
                progress?.Report(100);
            }

            return datasetId;
        }
    }
}
