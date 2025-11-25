using CsvEditorApp.Domain.Aggregates;

namespace CsvEditorApp.Application.Features.DatasetFeature
{
    /// <summary>
    /// The application state for the CSV data management feature.
    /// </summary>
    public record DatasetState
    {
        /// <summary>
        /// The currently loaded Dataset Aggregate (contains all records).
        /// </summary>
        public Dataset? CurrentDataset { get; init; }

        /// <summary>
        /// ID of the currently active dataset.
        /// </summary>
        public string? ActiveDatasetId { get; init; }

        /// <summary>
        /// List of all available dataset IDs the user can load.
        /// </summary>
        public IReadOnlyList<string> AvailableDatasetIds { get; init; } = new List<string>().AsReadOnly();

        /// <summary>
        /// The loading status for API/DB requests.
        /// </summary>
        public bool IsLoading { get; init; }

        /// <summary>
        /// Stores any error message encountered during loading or processing.
        /// </summary>
        public string? ErrorMessage { get; init; }

        // --- Upload UI state ---
        /// <summary>
        /// When true, an import/upload is in progress.
        /// </summary>
        public bool IsUploading { get; init; }

        /// <summary>
        /// Progress indicator for current upload (0-100).
        /// </summary>
        public double UploadProgress { get; init; }

        /// <summary>
        /// Informational message shown after upload completes or fails.
        /// </summary>
        public string? UploadMessage { get; init; }
    }

    /// <summary>
    /// Action dispatched when the application starts to load the list of available datasets.
    /// </summary>
    public record LoadAvailableDatasetsAction;

    /// <summary>
    /// Action dispatched when the list of available datasets is successfully retrieved.
    /// </summary>
    public record LoadAvailableDatasetsSuccessAction(IReadOnlyList<string> DatasetIds);

    /// <summary>
    /// Action dispatched when the user selects a dataset to load.
    /// </summary>
    public record LoadDatasetAction(string DatasetId);

    /// <summary>
    /// Action dispatched when the dataset is successfully loaded from the repository.
    /// </summary>
    public record LoadDatasetSuccessAction(Dataset LoadedDataset);

    /// <summary>
    /// Action dispatched by a UI component when a record is edited by the user.
    /// This triggers the domain logic within the Dataset Aggregate and generates a domain event.
    /// </summary>
    /// <param name="RecordId">The ID of the record being edited.</param>
    /// <param name="NewJsonData">The new JSON content for the record.</param>
    public record UpdateRecordContentAction(string RecordId, string NewJsonData);

    /// <summary>
    /// Explicit intent action to persist a single LocalRecord to storage.
    /// Effects will perform persistence and then refresh the aggregate state.
    /// </summary>
    public record SaveRecordAction(CsvEditorApp.Domain.Entities.LocalRecord Record);

    /// <summary>
    /// Action used to upload/import a new dataset file from the client.
    /// Payload contains raw file bytes and the original file name.
    /// </summary>
    public record UploadDatasetAction(byte[] FileBytes, string FileName);

    public record UploadDatasetStartedAction;
    public record UploadDatasetProgressAction(double Progress);
    public record UploadDatasetSuccessAction(string Message);
    public record UploadDatasetFailedAction(string ErrorMessage);

    /// <summary>
    /// Action dispatched after the domain logic has updated the Dataset Aggregate 
    /// and produced a new state.
    /// </summary>
    public record DatasetUpdatedAction(Dataset UpdatedDataset);

    /// <summary>
    /// Action dispatched on any failure during data operations.
    /// </summary>
    public record DatasetErrorAction(string ErrorMessage);
}
