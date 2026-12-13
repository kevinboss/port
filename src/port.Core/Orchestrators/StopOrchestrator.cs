using System.Reactive.Subjects;

namespace port.Orchestrators;

public sealed class StopOrchestrator : IStopOrchestrator
{
    private readonly IGetRunningContainersQuery _getRunningContainersQuery;
    private readonly IStopContainerCommand _stopContainerCommand;
    private readonly Subject<OrchestrationEvent> _events = new();

    public StopOrchestrator(
        IGetRunningContainersQuery getRunningContainersQuery,
        IStopContainerCommand stopContainerCommand
    )
    {
        _getRunningContainersQuery = getRunningContainersQuery;
        _stopContainerCommand = stopContainerCommand;
    }

    public IObservable<OrchestrationEvent> Events => _events;

    public void Dispose()
    {
        _events.Dispose();
    }

    public async Task<StopResult> ExecuteAsync(
        string containerName,
        CancellationToken cancellationToken
    )
    {
        _events.OnNext(new StatusEvent("Getting running containers"));
        var containers = await _getRunningContainersQuery
            .QueryAsync(cancellationToken)
            .ToListAsync(cancellationToken);
        var container = containers.SingleOrDefault(c => c.ContainerName == containerName)
            ?? throw new InvalidOperationException(
                $"No running container named '{containerName}' found"
            );

        _events.OnNext(new StatusEvent($"Stopping container '{container.ContainerName}'"));
        await _stopContainerCommand.ExecuteAsync(container.Id, cancellationToken);
        return new StopResult(container.Id, container.ContainerName);
    }
}
