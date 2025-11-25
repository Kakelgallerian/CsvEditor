namespace CsvEditorApp.Application.Effects
{
    using CsvEditorApp.Domain.Events;
    using CsvEditorApp.Domain.Interfaces;
    using Features.DatasetFeature;
    using Fluxor;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Effects that respond to Domain Events emitted by Aggregates.
    /// These effects are separated from UI-triggered Effects to keep concerns clear.
    /// </summary>
    public class DomainEventEffects
    {
        private readonly IDatasetRepository _repository;
        private readonly ILogger<DomainEventEffects> _logger;

        public DomainEventEffects(IDatasetRepository repository, ILogger<DomainEventEffects> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        // Keep domain-event handlers as no-ops for persistence. Persistence occurs via SaveRecordAction below.
        [EffectMethod]
        public Task HandleRecordUpdatedEvent(RecordUpdatedEvent evt, IDispatcher dispatcher)
        {
            return Task.CompletedTask;
        }

        // Explicit save intent triggered from UI or other application code.
        [EffectMethod]
        public async Task HandleSaveRecordAction(SaveRecordAction action, IDispatcher dispatcher)
        {
            try
            {
                await _repository.SaveRecordAsync(action.Record);

                // After save, reload the dataset so the UI gets a fresh aggregate instance.
                var dataset = await _repository.GetDatasetAsync(action.Record.DatasetId);
                if (dataset != null)
                {
                    dispatcher.Dispatch(new DatasetUpdatedAction(dataset));
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save record {RecordId} in dataset {DatasetId}.", action.Record.RecordId, action.Record.DatasetId);
                dispatcher.Dispatch(new DatasetErrorAction($"Failed to save record: {ex.Message}"));
            }
        }
    }
}
