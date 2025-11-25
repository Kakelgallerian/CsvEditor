namespace CsvEditorApp.Application.Effects
{
    using CsvEditorApp.Application.Features.DatasetFeature;
    using CsvEditorApp.Domain.Interfaces;
    using Fluxor;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;

    public class DatasetEffects
    {
        private readonly IDatasetRepository _repository;
        private readonly ILogger<DatasetEffects> _logger;
        private readonly IState<DatasetState> _state;

        public DatasetEffects(IDatasetRepository repository, ILogger<DatasetEffects> logger, IState<DatasetState> state)
        {
            _repository = repository;
            _logger = logger;
            _state = state;
        }

        [EffectMethod]
        public async Task HandleLoadAvailableDatasetsAction(LoadAvailableDatasetsAction action, IDispatcher dispatcher)
        {
            try
            {
                var datasetIds = await _repository.GetAllAvailableDatasetIdsAsync();
                dispatcher.Dispatch(new LoadAvailableDatasetsSuccessAction(datasetIds.ToList().AsReadOnly()));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load available dataset IDs.");
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to load dataset list: {ex.Message}"));
            }
        }

        [EffectMethod]
        public async Task HandleLoadDatasetAction(LoadDatasetAction action, IDispatcher dispatcher)
        {
            try
            {
                var dataset = await _repository.GetDatasetAsync(action.DatasetId);
                if (dataset == null)
                {
                    dispatcher.Dispatch(new DatasetErrorAction($"Dataset ID '{action.DatasetId}' not found."));
                    return;
                }
                dispatcher.Dispatch(new LoadDatasetSuccessAction(dataset));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load dataset {DatasetId}.", action.DatasetId);
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to load dataset: {ex.Message}"));
            }
        }

        [EffectMethod]
        public async Task HandleUpdateRecordContentAction(UpdateRecordContentAction action, IDispatcher dispatcher)
        {
            try
            {
                var dataset = _state.Value.CurrentDataset;
                if (dataset == null)
                {
                    dispatcher.Dispatch(new DatasetErrorAction("Cannot update record: No active dataset."));
                    return;
                }

                var updatedRecord = dataset.UpdateRecordContent(action.RecordId, action.NewJsonData);
                if (updatedRecord == null)
                {
                    // No change or record not found; no-op
                    return;
                }

                // Persist only the updated record
                await _repository.SaveRecordAsync(updatedRecord);

                // Dispatch an action that updates the in-memory state with the single updated record
                dispatcher.Dispatch(new UpdateRecordInStateSuccessAction(updatedRecord));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update record {RecordId}.", action.RecordId);
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to update record: {ex.Message}"));
            }
        }

        [EffectMethod]
        public async Task HandleAddNewRecordAction(AddNewRecordAction action, IDispatcher dispatcher)
        {
            try
            {
                var dataset = _state.Value.CurrentDataset;
                if (dataset == null)
                {
                    dispatcher.Dispatch(new DatasetErrorAction("Cannot add record: No active dataset."));
                    return;
                }

                // Create a new record with a new ID and empty data based on existing headers
                var recordId = Guid.NewGuid().ToString();
                var jsonData = "{}";

                var firstRecord = dataset.Records.FirstOrDefault();
                if (firstRecord != null)
                {
                    var headers = JsonSerializer.Deserialize<Dictionary<string, object?>>(firstRecord.JsonData);
                    if (headers != null)
                    {
                        var newDict = headers.Keys.ToDictionary(k => k, k => (object?)string.Empty);
                        jsonData = JsonSerializer.Serialize(newDict);
                    }
                }

                var newRecord = new CsvEditorApp.Domain.Entities.LocalRecord(dataset.Id, recordId, jsonData, true, DateTime.UtcNow);
                await _repository.SaveRecordAsync(newRecord); // SaveRecordAsync performs an upsert
                dispatcher.Dispatch(new AddNewRecordSuccessAction(newRecord));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add new record.");
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to add record: {ex.Message}"));
            }
        }

        [EffectMethod]
        public async Task HandleDeleteRecordAction(DeleteRecordAction action, IDispatcher dispatcher)
        {
            try
            {
                await _repository.DeleteRecordAsync(action.Record);
                dispatcher.Dispatch(new DeleteRecordSuccessAction(action.Record.RecordId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete record {RecordId}.", action.Record.RecordId);
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to delete record: {ex.Message}"));
            }
        }

        // Note: upload handling moved to ImportEffects for separation of concerns.
    }
}
