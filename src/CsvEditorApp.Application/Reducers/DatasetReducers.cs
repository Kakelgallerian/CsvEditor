namespace CsvEditorApp.Application.Reducers
{
    using CsvEditorApp.Application.Features.DatasetFeature;
    using Fluxor;

    public static class DatasetReducers
    {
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

        [ReducerMethod]
        public static DatasetState OnLoadDatasetAction(DatasetState state, LoadDatasetAction action) =>
            state with
            {
                IsLoading = true,
                ActiveDatasetId = action.DatasetId,
                ErrorMessage = null,
                CurrentDataset = null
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

        [ReducerMethod]
        public static DatasetState OnDatasetUpdatedAction(DatasetState state, DatasetUpdatedAction action)
        {
            return state with
            {
                CurrentDataset = action.UpdatedDataset,
                ActiveDatasetId = action.UpdatedDataset?.Id,
                ErrorMessage = null
            };
        }

        [ReducerMethod]
        public static DatasetState OnDatasetErrorAction(DatasetState state, DatasetErrorAction action) =>
            state with
            {
                IsLoading = false,
                ErrorMessage = action.ErrorMessage
            };
    }
}
