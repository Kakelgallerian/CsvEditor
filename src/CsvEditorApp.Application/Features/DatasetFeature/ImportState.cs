namespace CsvEditorApp.Application.Features.DatasetFeature
{
    public record ImportState
    {
        public bool IsUploading { get; init; }
        public double UploadProgress { get; init; }
        public string? UploadMessage { get; init; }
        public string? ErrorMessage { get; init; }
        public string? LastImportedDatasetId { get; init; }
    }
}
