using CsvEditorApp.Domain.Events;

namespace CsvEditorApp.Domain.Entities
{
    /// <summary>
    /// Represents a single record (row) of data managed by the application.
    /// This entity is designed to be persistence-agnostic.
    /// </summary>
    public class LocalRecord
    {
        // Composite Key components
        public string DatasetId { get; init; } = string.Empty;
        public string RecordId { get; init; } = string.Empty;

        /// <summary>
        /// The unique primary key for persistence (DatasetId|RecordId).
        /// This is used by the LocalDbService (Infrastructure) for atomic upserts.
        /// </summary>
        public string CompositeKey => $"{DatasetId}|{RecordId}";

        /// <summary>
        /// The dynamic data content stored as a JSON string.
        /// This is schema-less and holds the actual CSV cell values.
        /// </summary>
        public string JsonData { get; private set; } = "{}";

        /// <summary>
        /// Flag indicating if the record has local, unsynced changes.
        /// </summary>
        public bool IsDraft { get; private set; }

        public DateTime LastModified { get; private set; }

        /// <summary>
        /// Required by SQLite-net-pcl for deserialization from the database.
        /// </summary>
        public LocalRecord()
        {
        }

        public LocalRecord(string datasetId, string recordId, string jsonData, bool isDraft = false, DateTime? lastModified = null)
        {
            DatasetId = datasetId;
            RecordId = recordId;
            JsonData = jsonData;
            IsDraft = isDraft;
            LastModified = lastModified ?? DateTime.UtcNow;
        }

        // --- Domain Logic ---

        /// <summary>
        /// Updates the content of the record. This method encapsulates the business rule
        /// that any content update automatically flags the record as a draft.
        /// </summary>
        /// <param name="newJsonData">The new JSON string data.</param>
        /// <returns>A tuple indicating success and the Domain Event generated.</returns>
        public (bool success, RecordUpdatedEvent? domainEvent) UpdateContent(string newJsonData)
        {
            if (JsonData == newJsonData)
            {
                return (false, null); // No change, no action needed
            }

            JsonData = newJsonData;
            IsDraft = true;
            LastModified = DateTime.UtcNow;

            // Generate a domain event to signal the change to the application layer
            var recordEvent = new RecordUpdatedEvent(this);
            return (true, recordEvent);
        }

        /// <summary>
        /// Marks the record as successfully synchronized with the backend.
        /// </summary>
        public void MarkAsSynced()
        {
            IsDraft = false;
        }
    }
}
