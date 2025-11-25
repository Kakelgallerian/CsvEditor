namespace CsvEditorApp.Application.Reducers
{
    using CsvEditorApp.Application.Features.DatasetFeature;
    using CsvEditorApp.Domain.Aggregates;
    using Fluxor;
    using System.Linq;

    public static class DatasetReducers
    {
        [ReducerMethod]
        public static DatasetState OnLoadAvailableDatasetsAction(DatasetState state, LoadAvailableDatasetsAction action) =>
        state with
        {
            // Do not toggle IsLoading here to allow background refresh without clearing current dataset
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

        // New reducer: efficiently update a single record within the current in-memory dataset
        [ReducerMethod]
        public static DatasetState OnUpdateRecordInStateSuccessAction(DatasetState state, UpdateRecordInStateSuccessAction action)
        {
            if (state.CurrentDataset == null) return state;

            var updatedRecords = state.CurrentDataset.Records
                .Select(r => r.RecordId == action.UpdatedRecord.RecordId ? action.UpdatedRecord : r)
                .ToList();

            var newDataset = new Dataset(state.CurrentDataset.Id, updatedRecords);
            return state with { CurrentDataset = newDataset };
        }

        // Reducer for adding a new record to the in-memory dataset
        [ReducerMethod]
        public static DatasetState OnAddNewRecordSuccessAction(DatasetState state, AddNewRecordSuccessAction action)
        {
            if (state.CurrentDataset == null) return state;
            var newRecords = state.CurrentDataset.Records.ToList();
            newRecords.Add(action.NewRecord);
            var newDataset = new Dataset(state.CurrentDataset.Id, newRecords);
            return state with { CurrentDataset = newDataset };
        }

        // Reducer for deleting a record from the in-memory dataset
        [ReducerMethod]
        public static DatasetState OnDeleteRecordSuccessAction(DatasetState state, DeleteRecordSuccessAction action)
        {
            if (state.CurrentDataset == null) return state;
            var updatedRecords = state.CurrentDataset.Records
                .Where(r => r.RecordId != action.DeletedRecordId)
                .ToList();
            var newDataset = new Dataset(state.CurrentDataset.Id, updatedRecords);
            return state with { CurrentDataset = newDataset };
        }
    }
}
