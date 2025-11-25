using CsvEditorApp.Domain.Aggregates;
using CsvEditorApp.Domain.Entities;

namespace CsvEditorApp.Domain.Interfaces
{
    /// <summary>
    /// Repository interface for interacting with the main Dataset aggregate.
    /// This contract represents the high-level data persistence operations
    /// required by the Application layer.
    /// </summary>
    public interface IDatasetRepository
    {
        /// <summary>
        /// Retrieves the entire Dataset Aggregate, including all LocalRecords.
        /// </summary>
        /// <param name="datasetId">The unique ID of the dataset to retrieve.</param>
        /// <returns>The Dataset aggregate root, or null if not found.</returns>
        Task<Dataset?> GetDatasetAsync(string datasetId);

        /// <summary>
        /// Persists a single updated LocalRecord to the underlying data store.
        /// This is typically used to perform an atomic upsert/update operation.
        /// </summary>
        /// <param name="record">The record to save.</param>
        Task SaveRecordAsync(LocalRecord record);

        /// <summary>
        /// Asynchronously deletes the specified local record from the data store.
        /// </summary>
        /// <param name="record">The local record to delete. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous delete operation.</returns>
        Task DeleteRecordAsync(LocalRecord record);

        /// <summary>
        /// Asynchronously retrieves the identifiers of all datasets that are currently available.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of strings, each
        /// representing the identifier of an available dataset. The collection will be empty if no datasets are
        /// available.</returns>
        Task<IEnumerable<string>> GetAllAvailableDatasetIdsAsync();

        /// <summary>
        /// Ensures that the required seed data is present in the underlying data store asynchronously.
        /// </summary>
        /// <remarks>Call this method during application startup to guarantee that initial data is
        /// available before performing operations that depend on it. This method is safe to call multiple times; it
        /// will not duplicate existing seed data.</remarks>
        /// <returns>A task that represents the asynchronous operation. The task completes when the seed data has been verified
        /// or inserted.</returns>
        Task EnsureDataSeededAsync();

        /// <summary>
        /// Updates a single record inside the dataset using domain logic and returns a new Dataset instance
        /// reflecting the change. The repository implementation may persist the change.
        /// </summary>
        /// <param name="datasetId">The ID of the dataset containing the record.</param>
        /// <param name="recordId">The ID of the record to update.</param>
        /// <param name="newJsonData">The new JSON data to set on the record.</param>
        /// <returns>A task that represents the asynchronous operation.
        /// The updated Dataset instance, or null if the dataset or record was not found.</returns>
        Task<Dataset?> UpdateRecordAndReturnNewDatasetAsync(string datasetId, string recordId, string newJsonData);

        /// <summary>
        /// Imports a dataset from the specified CSV stream and returns the unique identifier of the imported dataset.
        /// </summary>
        /// <param name="fileName">The name to assign to the imported dataset. Cannot be null or empty.</param>
        /// <param name="csvContent">A stream containing the CSV data to import. The stream must be readable and positioned at the beginning of
        /// the CSV content.</param>
        /// <param name="progress">An optional progress reporter that receives progress updates as a double between 0.0 and 1.0.</param>
        /// <param name="ct">An optional cancellation token to cancel the import operation.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the unique identifier of the
        /// imported dataset as a string.</returns>
        Task<string> ImportDatasetAsync(string fileName, Stream csvContent, IProgress<double>? progress = null, CancellationToken ct = default);
    }
}
