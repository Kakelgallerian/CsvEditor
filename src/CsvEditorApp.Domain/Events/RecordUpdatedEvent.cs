using CsvEditorApp.Domain.Entities;

namespace CsvEditorApp.Domain.Events
{
    /// <summary>
    /// Signals that the content of a specific LocalRecord has been updated.
    /// This is dispatched to the Application layer (Fluxor Effects) to handle 
    /// side effects like persistence (SQLite auto-save).
    /// </summary>
    public record RecordUpdatedEvent : IDomainEvent
    {
        public LocalRecord UpdatedRecord { get; }
        public DateTime OccurredOn { get; } = DateTime.UtcNow;

        public RecordUpdatedEvent(LocalRecord updatedRecord)
        {
            UpdatedRecord = updatedRecord ?? throw new ArgumentNullException(nameof(updatedRecord));
        }
    }
}
