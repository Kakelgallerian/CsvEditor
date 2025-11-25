using CsvEditorApp.Domain.Entities;
using CsvEditorApp.Domain.Events;

namespace CsvEditorApp.Domain.Aggregates
{
    /// <summary>
    /// The Aggregate Root for a collection of LocalRecords, enforcing consistency 
    /// and encapsulating operations that span multiple records or the entire dataset.
    /// </summary>
    public class Dataset
    {
        public string Id { get; }
        public IReadOnlyList<LocalRecord> Records { get; private set; }

        // A list to hold domain events generated during this transaction
        private readonly List<IDomainEvent> _domainEvents = new();
        public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

        public Dataset(string id, IEnumerable<LocalRecord> initialRecords)
        {
            Id = id;
            Records = initialRecords.ToList();
        }

        /// <summary>
        /// Finds a record by its unique ID and updates its content, generating a domain event.
        /// This method enforces the invariant that all updates happen through the Aggregate Root.
        /// </summary>
        /// <param name="recordId">The unique ID of the record to update.</param>
        /// <param name="newJsonData">The new content.</param>
        /// <returns>The updated LocalRecord if successful, otherwise null.</returns>
        public LocalRecord? UpdateRecordContent(string recordId, string newJsonData)
        {
            var existingRecord = Records.FirstOrDefault(r => r.RecordId == recordId);

            if (existingRecord == null)
            {
                return null;
            }

            var (success, domainEvent) = existingRecord.UpdateContent(newJsonData);

            if (success && domainEvent != null)
            {
                // Add the event to the list for the Application layer (Fluxor Effect) to process
                _domainEvents.Add(domainEvent);
                return existingRecord;
            }

            return null; // No effective change
        }

        /// <summary>
        /// Clears all accumulated domain events after they have been dispatched/handled.
        /// </summary>
        public void ClearDomainEvents() => _domainEvents.Clear();
    }
}
