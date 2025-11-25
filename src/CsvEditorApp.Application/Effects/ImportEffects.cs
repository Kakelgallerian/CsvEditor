namespace CsvEditorApp.Application.Effects
{
    using System;
    using System.Threading.Tasks;
    using CsvEditorApp.Domain.Interfaces;
    using CsvEditorApp.Application.Features.DatasetFeature;
    using Fluxor;
    using Microsoft.Extensions.Logging;

    public class ImportEffects
    {
        private readonly IDatasetRepository _repository;
        private readonly ILogger<ImportEffects> _logger;

        public ImportEffects(IDatasetRepository repository, ILogger<ImportEffects> logger)
        {
            _repository = repository;
            _logger = logger;
        }

        [EffectMethod]
        public async Task HandleUploadDatasetAction(UploadDatasetAction action, IDispatcher dispatcher)
        {
            if (action.CsvStream == null)
            {
                dispatcher.Dispatch(new UploadDatasetFailedAction("No stream provided for upload."));
                return;
            }

            try
            {
                dispatcher.Dispatch(new UploadDatasetStartedAction());

                var progress = new Progress<double>(p =>
                {
                    // Clamp progress 0..100
                    var pct = p;
                    if (pct < 0) pct = 0;
                    if (pct > 100) pct = 100;
                    dispatcher.Dispatch(new UploadDatasetProgressAction(pct));
                });

                // Call repository import with provided progress and cancellation token
                var newDatasetId = await _repository.ImportDatasetAsync(action.FileName, action.CsvStream, progress, action.CancellationToken);

                dispatcher.Dispatch(new UploadDatasetSuccessAction($"Upload complete for dataset {newDatasetId}."));
                dispatcher.Dispatch(new LoadAvailableDatasetsAction());
                dispatcher.Dispatch(new LoadDatasetAction(newDatasetId));
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Import cancelled by user.");
                dispatcher.Dispatch(new UploadDatasetFailedAction("Upload cancelled."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Upload failed.");
                dispatcher.Dispatch(new UploadDatasetFailedAction(ex.Message));
            }
            finally
            {
                // best-effort: try to dispose stream if still open
                try
                {
                    action.CsvStream?.Dispose();
                }
                catch
                {
                    // ignore
                }
            }
        }
    }
}
