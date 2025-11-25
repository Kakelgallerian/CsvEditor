namespace CsvEditorApp.Application.Reducers
{
    using CsvEditorApp.Application.Features.DatasetFeature;
    using Fluxor;

    public static class ImportReducers
    {
        [ReducerMethod]
        public static ImportState OnUploadDatasetAction(ImportState state, UploadDatasetAction action) =>
            state with
            {
                IsUploading = true,
                UploadProgress = 0,
                UploadMessage = null,
                ErrorMessage = null,
                LastImportedDatasetId = null
            };

        [ReducerMethod]
        public static ImportState OnUploadDatasetStartedAction(ImportState state, UploadDatasetStartedAction action) =>
            state with { IsUploading = true, UploadProgress = 0 };

        [ReducerMethod]
        public static ImportState OnUploadDatasetProgressAction(ImportState state, UploadDatasetProgressAction action) =>
            state with { UploadProgress = action.Progress };

        [ReducerMethod]
        public static ImportState OnUploadDatasetSuccessAction(ImportState state, UploadDatasetSuccessAction action) =>
            state with { IsUploading = false, UploadMessage = action.Message, UploadProgress = 100 };

        [ReducerMethod]
        public static ImportState OnUploadDatasetFailedAction(ImportState state, UploadDatasetFailedAction action) =>
            state with { IsUploading = false, ErrorMessage = action.ErrorMessage, UploadProgress = 0 };
    }
}
