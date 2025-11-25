namespace CsvEditorApp.Application.Effects
{
    using CsvEditorApp.Application.Features.DatasetFeature;
    using CsvEditorApp.Domain.Interfaces;
    using Fluxor;
    using Microsoft.Extensions.Logging;
    using System;
    using System.Linq;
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
                var datasetId = _state.Value.ActiveDatasetId;
                if (string.IsNullOrEmpty(datasetId))
                {
                    dispatcher.Dispatch(new DatasetErrorAction("Cannot update record: No active dataset."));
                    return;
                }
                var updatedDataset = await _repository.UpdateRecordAndReturnNewDatasetAsync(datasetId, action.RecordId, action.NewJsonData);
                if (updatedDataset == null)
                {
                    dispatcher.Dispatch(new DatasetErrorAction("Failed to update record: updated dataset not returned by repository."));
                    return;
                }
                dispatcher.Dispatch(new DatasetUpdatedAction(updatedDataset));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update record {RecordId}.", action.RecordId);
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to update record: {ex.Message}"));
            }
        }

        // Note: upload handling moved to ImportEffects (separation of concerns)
    }
}
