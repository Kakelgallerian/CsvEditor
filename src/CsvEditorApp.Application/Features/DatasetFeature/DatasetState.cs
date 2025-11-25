namespace CsvEditorApp.Application.Features.DatasetFeature
{
    using CsvEditorApp.Domain.Aggregates;
    using System.Collections.Generic;

    public record DatasetState
    {
        public Dataset? CurrentDataset { get; init; }
        public string? ActiveDatasetId { get; init; }
        public IReadOnlyList<string> AvailableDatasetIds { get; init; } = new List<string>().AsReadOnly();
        public bool IsLoading { get; init; }
        public string? ErrorMessage { get; init; }
    }

    // kept action records relevant to dataset loading/editing here (import actions moved to ImportActions.cs)
    public record LoadAvailableDatasetsAction;
    public record LoadAvailableDatasetsSuccessAction(IReadOnlyList<string> DatasetIds);
    public record LoadDatasetAction(string DatasetId);
    public record LoadDatasetSuccessAction(Dataset LoadedDataset);
    public record UpdateRecordContentAction(string RecordId, string NewJsonData);
    public record SaveRecordAction(CsvEditorApp.Domain.Entities.LocalRecord Record);
    public record DatasetUpdatedAction(Dataset UpdatedDataset);
    public record DatasetErrorAction(string ErrorMessage);
}
