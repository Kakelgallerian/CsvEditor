namespace CsvEditorApp.Infrastructure
{
    using CsvEditorApp.Domain.Interfaces;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    public class DatasetRepository : IDatasetRepository
    {
        private readonly ILocalDbService _localDbService;

        public DatasetRepository(ILocalDbService localDbService)
        {
            _localDbService = localDbService;
        }

        public async Task<Domain.Aggregates.Dataset?> GetDatasetAsync(string datasetId)
        {
            await _localDbService.InitializeAsync();
            var records = await _localDbService.GetRecordsByDatasetIdAsync(datasetId);
            if (records == null || !records.Any())
            {
                return null;
            }
            return new Domain.Aggregates.Dataset(datasetId, records);
        }

        public async Task SaveRecordAsync(Domain.Entities.LocalRecord record)
        {
            await _localDbService.InitializeAsync();
            await _localDbService.SaveRecordAsync(record);
        }

        public async Task DeleteRecordAsync(Domain.Entities.LocalRecord record)
        {
            await _localDbService.InitializeAsync();
            await _localDbService.DeleteRecordAsync(record);
        }

        public async Task<IEnumerable<string>> GetAllAvailableDatasetIdsAsync()
        {
            await _localDbService.InitializeAsync();
            return await _localDbService.GetDistinctDatasetIdsAsync();
        }

        public async Task EnsureDataSeededAsync()
        {
            await _localDbService.InitializeAsync();
        }

        public async Task<Domain.Aggregates.Dataset?> UpdateRecordAndReturnNewDatasetAsync(string datasetId, string recordId, string newJsonData)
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
                return dataset;
            }
            await _localDbService.SaveRecordAsync(updatedRecord);
            var reloaded = await GetDatasetAsync(datasetId);
            return reloaded;
        }

        public async Task<string> ImportDatasetAsync(string fileName, Stream csvContent, IProgress<double>? progress = null, CancellationToken ct = default)
        {
            await _localDbService.InitializeAsync();
            var newDatasetId = await _localDbService.ImportDatasetAsync(fileName, csvContent, progress, ct);
            return newDatasetId;
        }
    }
}
