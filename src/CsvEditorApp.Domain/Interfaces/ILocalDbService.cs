using CsvEditorApp.Domain.Entities;

namespace CsvEditorApp.Domain.Interfaces
{
    /// <summary>
    /// Infrastructure service interface for low-level, local database operations.
    /// This defines the contract for interacting with the SQLite database 
    /// implementation in the Infrastructure layer.
    /// </summary>
    public interface ILocalDbService
    {
        /// <summary>
        /// Initializes the local database, ensuring the necessary tables are created.
        /// </summary>
        Task InitializeAsync();

        /// <summary>
        /// Retrieves all LocalRecords associated with a specific dataset.
        /// </summary>
        /// <param name="datasetId">The unique ID of the dataset.</param>
        /// <returns>A collection of LocalRecords.</returns>
        Task<IEnumerable<LocalRecord>> GetRecordsByDatasetIdAsync(string datasetId);

        /// <summary>
        /// Performs an upsert operation on a single LocalRecord using its CompositeKey.
        /// </summary>
        /// <param name="record">The LocalRecord entity to save/update.</param>
        Task SaveRecordAsync(LocalRecord record);

        /// <summary>
        /// Retrieves a list of all distinct dataset IDs stored locally.
        /// </summary>
        Task<IEnumerable<string>> GetDistinctDatasetIdsAsync();

        /// <summary>
        /// Imports CSV content into the local database as a new dataset and returns the generated dataset ID.
        /// The CSV stream will be parsed into LocalRecord rows. The implementer should treat this as a transactional operation.
        /// </summary>
        Task<string> ImportDatasetAsync(string fileName, Stream csvContent);
    }
}
