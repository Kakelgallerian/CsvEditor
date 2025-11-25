using CsvEditorApp.Domain.Entities;
using CsvEditorApp.Domain.Interfaces;
using SQLite;
using System.Text;
using CsvHelper;
using System.Globalization;

namespace CsvEditorApp.Infrastructure.Persistence
{
    /// <summary>
    /// Implementation of the ILocalDbService using SQLite-net-pcl.
    /// This handles low-level database operations.
    /// </summary>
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

        /// <inheritdoc/>
        public async Task InitializeAsync()
        {
            if (_database == null)
            {
                var db = await GetDatabaseAsync();

                // LocalRecord is defined in CsvEditorApp.Domain
                await db.CreateTableAsync<LocalRecord>();
                await EnsureDataSeededAsync();
            }
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<LocalRecord>> GetRecordsByDatasetIdAsync(string datasetId)
        {
            var db = await GetDatabaseAsync();
            string prefix = $"{datasetId}|%";

            // LocalRecord is defined in CsvEditorApp.Domain
            return await db.QueryAsync<LocalRecord>(
                "SELECT * FROM LocalRecord WHERE CompositeKey LIKE ?", prefix);
        }

        /// <inheritdoc/>
        public async Task SaveRecordAsync(LocalRecord record)
        {
            var db = await GetDatabaseAsync();
            await db.InsertOrReplaceAsync(record);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<string>> GetDistinctDatasetIdsAsync()
        {
            var db = await GetDatabaseAsync();

            // LocalRecord is defined in CsvEditorApp.Domain
            var allRecords = await db.Table<LocalRecord>().ToListAsync();

            return allRecords
                .Select(r => r.DatasetId)
                .Distinct()
                .OrderBy(id => id);
        }

        private async Task EnsureDataSeededAsync()
        {
            var db = await GetDatabaseAsync();

            // Check if the seed data already exists
            var existingRecords = await db.Table<LocalRecord>().ToListAsync();

            if (existingRecords.Any())
            {
                // Seed data already exists; no action needed
                return;
            }

            // Insert seed data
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

        /// <inheritdoc/>
        public async Task<string> ImportDatasetAsync(string fileName, Stream csvContent)
        {
            if (csvContent == null) throw new ArgumentNullException(nameof(csvContent));
            await InitializeAsync();

            // Use CsvHelper to parse robustly
            using var reader = new StreamReader(csvContent, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            // Read header
            await csv.ReadAsync();
            csv.ReadHeader();
            var header = csv.HeaderRecord ?? Array.Empty<string>();

            // Create dataset id from file name and timestamp
            var baseId = Path.GetFileNameWithoutExtension(fileName) ?? "ImportedDataset";
            var datasetId = $"{baseId}_{DateTime.UtcNow:yyyyMMddHHmmss}";

            var records = new List<LocalRecord>();
            int rowIndex = 0;
            while (await csv.ReadAsync())
            {
                rowIndex++;
                var dict = new Dictionary<string, object?>();
                foreach (var head in header)
                {
                    var value = csv.GetField(head);
                    dict[head] = value;
                }

                var json = System.Text.Json.JsonSerializer.Serialize(dict);
                var recordId = rowIndex.ToString();
                records.Add(new LocalRecord(datasetId, recordId, json, false, DateTime.UtcNow));
            }

            var db = await GetDatabaseAsync();
            // Insert all records in a transaction
            await db.RunInTransactionAsync(conn =>
            {
                foreach (var record in records)
                {
                    conn.InsertOrReplace(record);
                }
            });

            return datasetId;
        }
    }
}
