using Fluxor;

namespace CsvEditorApp.Application.Features.DatasetFeature
{
    /// <summary>
    /// Defines the Fluxor Feature for managing the Import state.
    /// </summary>
    public class ImportFeature : Feature<ImportState>
    {
        public override string GetName() => "Import";

        /// <summary>
        /// Initializes the default state of the import feature.
        /// </summary>
        protected override ImportState GetInitialState() => new ImportState
        {
            IsUploading = false,
            UploadProgress = 0,
            UploadMessage = null,
            ErrorMessage = null,
            LastImportedDatasetId = null
        };
    }
}
