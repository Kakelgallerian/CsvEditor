namespace CsvEditorApp.Application.Features.DatasetFeature
{
    using System.IO;
    using System.Threading;

    // Actions dedicated to import workflow
    public record UploadDatasetAction(Stream CsvStream, string FileName, CancellationToken CancellationToken);
    public record UploadDatasetStartedAction;
    public record UploadDatasetProgressAction(double Progress);
    public record UploadDatasetSuccessAction(string Message);
    public record UploadDatasetFailedAction(string ErrorMessage);
}
