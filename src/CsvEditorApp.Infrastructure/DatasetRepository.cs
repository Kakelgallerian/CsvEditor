using CsvEditorApp.Domain.Aggregates;
using CsvEditorApp.Domain.Entities;
using CsvEditorApp.Domain.Interfaces;

namespace CsvEditorApp.Infrastructure
{
    /// <summary>
    /// Implementation of the IDatasetRepository using the ILocalDbService.
    /// This is responsible for translating persistence entities into the Domain Aggregate Root.
    /// </summary>
    public class DatasetRepository : IDatasetRepository
    {
        private readonly ILocalDbService _localDbService;

        public DatasetRepository(ILocalDbService localDbService)
        {
            _localDbService = localDbService;
        }

        /// <inheritdoc/>
        public async Task<Dataset?> GetDatasetAsync(string datasetId)
        {
            // 1. Ensure DB is initialized
            await _localDbService.InitializeAsync();

            // 2. Fetch all records (LocalRecord is defined in CsvEditorApp.Domain)
            var records = await _localDbService.GetRecordsByDatasetIdAsync(datasetId);

            if (records == null || !records.Any())
            {
                return null;
            }

            // 3. Reconstitute the Domain Aggregate Root (Dataset is defined in CsvEditorApp.Domain)
            return new Dataset(datasetId, records);
        }

        /// <inheritdoc/>
        public async Task SaveRecordAsync(LocalRecord record)
        {
            await _localDbService.InitializeAsync();
            await _localDbService.SaveRecordAsync(record);
        }

        /// <inheritdoc/>
        public async Task<IEnumerable<string>> GetAllAvailableDatasetIdsAsync()
        {
            await _localDbService.InitializeAsync();
            return await _localDbService.GetDistinctDatasetIdsAsync();
        }

        /// <inheritdoc/>
        public async Task EnsureDataSeededAsync()
        {
            await _localDbService.InitializeAsync();
        }

        /// <inheritdoc/>
        public async Task<Dataset?> UpdateRecordAndReturnNewDatasetAsync(string datasetId, string recordId, string newJsonData)
        {
            await _localDbService.InitializeAsync();

            var dataset = await GetDatasetAsync(datasetId);
            if (dataset == null)
            {
                return null;
            }

            var updatedRecord = dataset.UpdateRecordContent(recordId, newJsonData);
            if (updatedRecord == null)
            {
                return dataset; // no change
            }

            // Persist the updated record
            await _localDbService.SaveRecordAsync(updatedRecord);

            // Re-load dataset to produce a fresh immutable instance
            var reloaded = await GetDatasetAsync(datasetId);
            return reloaded;
        }

        /// <inheritdoc/>
        public async Task<string> ImportDatasetAsync(string fileName, Stream csvContent)
        {
            await _localDbService.InitializeAsync();

            // Delegate parsing and insertion to the LocalDbService implementation
            var newDatasetId = await _localDbService.ImportDatasetAsync(fileName, csvContent);

            // Return the created dataset id so callers can load it
            return newDatasetId;
        }
    }
}
