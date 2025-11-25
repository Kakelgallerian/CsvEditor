using Fluxor;

namespace CsvEditorApp.Application.Features.DatasetFeature
{
    /// <summary>
    /// Defines the Fluxor Feature for managing the Dataset state.
    /// </summary>
    public class DatasetFeature : Feature<DatasetState>
    {
        public override string GetName() => "Dataset";

        /// <summary>
        /// Initializes the default, empty state of the dataset feature.
        /// </summary>
        protected override DatasetState GetInitialState() => new DatasetState
        {
            CurrentDataset = null,
            ActiveDatasetId = null,
            AvailableDatasetIds = new List<string>().AsReadOnly(),
            IsLoading = false,
            ErrorMessage = null
        };
    }
}
