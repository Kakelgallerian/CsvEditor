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
        /// Asynchronously deletes the specified local record from the data store.
        /// </summary>
        /// <param name="record">The local record to delete. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous delete operation.</returns>
        Task DeleteRecordAsync(LocalRecord record);

        /// <summary>
        /// Retrieves a list of all distinct dataset IDs stored locally.
        /// </summary>
        Task<IEnumerable<string>> GetDistinctDatasetIdsAsync();

        /// <summary>
        /// Imports a dataset from the specified CSV stream asynchronously and returns the unique identifier of the
        /// imported dataset.
        /// </summary>
        /// <remarks>The import operation runs asynchronously and may take significant time for large
        /// datasets. The method does not validate the CSV format; invalid data may result in import failure. The
        /// returned identifier can be used to reference the imported dataset in subsequent operations.</remarks>
        /// <param name="fileName">The name of the dataset file to associate with the imported data. Cannot be null or empty.</param>
        /// <param name="csvContent">A stream containing the CSV data to import. The stream must be readable and positioned at the start of the
        /// CSV content.</param>
        /// <param name="progress">An optional progress reporter that receives updates on the import operation's completion percentage, ranging
        /// from 0.0 to 100.0.</param>
        /// <param name="ct">A cancellation token that can be used to cancel the import operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the unique identifier of the
        /// imported dataset as a string.</returns>
        Task<string> ImportDatasetAsync(string fileName, Stream csvContent, IProgress<double>? progress = null, CancellationToken ct = default);

        /// <summary>
        /// Asynchronously inserts a collection of local records into the data store in bulk.
        /// </summary>
        /// <remarks>This method performs the insert operation in bulk, which may improve performance
        /// compared to inserting records individually. The operation is performed asynchronously and can be cancelled
        /// using the provided cancellation token.</remarks>
        /// <param name="records">The collection of <see cref="LocalRecord"/> instances to insert. Cannot be null.</param>
        /// <param name="progress">An optional progress reporter that receives the completion percentage of the bulk insert operation. If null,
        /// progress is not reported.</param>
        /// <param name="ct">A cancellation token that can be used to cancel the bulk insert operation.</param>
        /// <returns>A task that represents the asynchronous bulk insert operation.</returns>
        Task BulkInsertRecordsAsync(IEnumerable<LocalRecord> records, IProgress<double>? progress = null, CancellationToken ct = default);
    }
}
