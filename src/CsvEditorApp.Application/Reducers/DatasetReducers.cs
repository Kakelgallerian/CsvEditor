using Fluxor;

namespace CsvEditorApp.Application.Reducers
{
    using Features.DatasetFeature; // Use relative namespace for convenience

    /// <summary>
    /// Static class containing the Fluxor Reducers for the Dataset Feature.
    /// These methods are pure functions that take the current state and an action, 
    /// and return a new, immutable state.
    /// </summary>
    public static class DatasetReducers
    {
        // --- 1. Load Available Datasets ---

        [ReducerMethod]
        public static DatasetState OnLoadAvailableDatasetsAction(DatasetState state, LoadAvailableDatasetsAction action) =>
            state with
            {
                IsLoading = true,
                ErrorMessage = null
            };

        [ReducerMethod]
        public static DatasetState OnLoadAvailableDatasetsSuccessAction(DatasetState state, LoadAvailableDatasetsSuccessAction action) =>
            state with
            {
                IsLoading = false,
                AvailableDatasetIds = action.DatasetIds
            };

        // --- 2. Load Specific Dataset ---

        [ReducerMethod]
        public static DatasetState OnLoadDatasetAction(DatasetState state, LoadDatasetAction action) =>
            state with
            {
                IsLoading = true,
                ActiveDatasetId = action.DatasetId,
                ErrorMessage = null,
                CurrentDataset = null // Clear previous data while loading new one
            };

        [ReducerMethod]
        public static DatasetState OnLoadDatasetSuccessAction(DatasetState state, LoadDatasetSuccessAction action) =>
            state with
            {
                IsLoading = false,
                CurrentDataset = action.LoadedDataset,
                ActiveDatasetId = action.LoadedDataset?.Id,
                ErrorMessage = null
            };

        // --- 3. Data Update ---

        [ReducerMethod]
        public static DatasetState OnDatasetUpdatedAction(DatasetState state, DatasetUpdatedAction action)
        {
            // A DatasetUpdatedAction occurs AFTER the domain logic (in the Effect) has run
            // and produced a new, consistent Dataset aggregate. We just update the state.
            return state with
            {
                CurrentDataset = action.UpdatedDataset,
                ActiveDatasetId = action.UpdatedDataset?.Id,
                ErrorMessage = null
                // Do not change IsLoading here; persistence runs as a separate Effect.
            };
        }

        // --- Upload reducers ---
        [ReducerMethod]
        public static DatasetState OnUploadDatasetAction(DatasetState state, UploadDatasetAction action) =>
            state with
            {
                IsUploading = true,
                UploadProgress = 0,
                UploadMessage = null,
                ErrorMessage = null
            };

        [ReducerMethod]
        public static DatasetState OnUploadDatasetStartedAction(DatasetState state, UploadDatasetStartedAction action) =>
            state with { IsUploading = true, UploadProgress = 0 };

        [ReducerMethod]
        public static DatasetState OnUploadDatasetProgressAction(DatasetState state, UploadDatasetProgressAction action) =>
            state with { UploadProgress = action.Progress };

        [ReducerMethod]
        public static DatasetState OnUploadDatasetSuccessAction(DatasetState state, UploadDatasetSuccessAction action) =>
            state with { IsUploading = false, UploadMessage = action.Message, UploadProgress = 100 };

        [ReducerMethod]
        public static DatasetState OnUploadDatasetFailedAction(DatasetState state, UploadDatasetFailedAction action) =>
            state with { IsUploading = false, UploadMessage = action.ErrorMessage };

        // --- 4. Error Handling ---

        [ReducerMethod]
        public static DatasetState OnDatasetErrorAction(DatasetState state, DatasetErrorAction action) =>
            state with
            {
                IsLoading = false,
                ErrorMessage = action.ErrorMessage
            };
    }
}
