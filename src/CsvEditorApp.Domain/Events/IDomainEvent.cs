namespace CsvEditorApp.Domain.Events
{
    /// <summary>
    /// Marker interface for all Domain Events.
    /// Used to identify messages that occurred within the domain and need to be processed
    /// by the Application layer (e.g., triggering a Fluxor Effect for persistence).
    /// </summary>
    public interface IDomainEvent
    {
        DateTime OccurredOn { get; }
    }
}
