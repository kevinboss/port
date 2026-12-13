namespace port.Orchestrators;

public interface IOrchestrator : IDisposable
{
    IObservable<OrchestrationEvent> Events { get; }
}
