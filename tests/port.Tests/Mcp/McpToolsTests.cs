using System.Reactive.Subjects;
using ModelContextProtocol;
using port.Mcp;
using port.Orchestrators;

namespace port.Tests.Mcp;

public class McpToolsTests
{
    [Fact]
    public async Task A_tool_response_carries_the_status_and_warning_messages_of_the_run()
    {
        using var events = new Subject<OrchestrationEvent>();

        var response = await EventCollector.InvokeAsync(events, () =>
        {
            events.OnNext(new StatusEvent("Pulling"));
            events.OnNext(new LayerProgressEvent("layer", "Downloading", 1, 2, false));
            events.OnNext(new WarningEvent("slow registry"));
            return Task.FromResult(42);
        });

        Assert.Equal(42, response.Result);
        Assert.Equal(["Pulling", "warning: slow registry"], response.Events);
    }

    [Theory]
    [InlineData(typeof(InvalidOperationException))]
    [InlineData(typeof(ArgumentException))]
    public async Task Expected_failures_reach_the_client_as_tool_errors_with_their_message(
        Type exceptionType
    )
    {
        var failure = (Exception)Activator.CreateInstance(exceptionType, "No such container")!;

        var exception = await Assert.ThrowsAsync<McpException>(() =>
            EventCollector.InvokeAsync<int>(() => throw failure)
        );

        Assert.Equal("No such container", exception.Message);
        Assert.Same(failure, exception.InnerException);
    }

    [Fact]
    public async Task Unexpected_failures_are_not_turned_into_tool_errors()
    {
        using var events = new Subject<OrchestrationEvent>();

        await Assert.ThrowsAsync<TimeoutException>(() =>
            EventCollector.InvokeAsync<int>(events, () => throw new TimeoutException())
        );
    }

    [Fact]
    public async Task The_run_tool_does_not_reset_unless_asked()
    {
        using var orchestrator = new RecordingOrchestrator();

        var response = await PortMcpTools.RunAsync(
            orchestrator,
            "Web",
            "1.27",
            cancellationToken: TestContext.Current.CancellationToken
        );

        Assert.Equal("run Web 1.27 reset=False", orchestrator.Call);
        Assert.Equal(["running"], response.Events);
    }

    [Fact]
    public async Task The_commit_tool_passes_overwrite_and_switch_to_the_right_parameters()
    {
        using var orchestrator = new RecordingOrchestrator();

        await PortMcpTools.CommitAsync(
            orchestrator,
            "Web.1.27",
            "clean",
            @switch: true,
            cancellationToken: TestContext.Current.CancellationToken
        );

        Assert.Equal("commit Web.1.27 clean overwrite=False switch=True", orchestrator.Call);
    }

    [Fact]
    public async Task The_remove_tool_defaults_to_no_tag_and_no_recursion()
    {
        using var orchestrator = new RecordingOrchestrator();

        await PortMcpTools.RemoveAsync(
            orchestrator,
            "Web",
            cancellationToken: TestContext.Current.CancellationToken
        );

        Assert.Equal("remove Web tag= recursive=False", orchestrator.Call);
    }

    private sealed class RecordingOrchestrator
        : IRunOrchestrator,
            ICommitOrchestrator,
            IRemoveOrchestrator
    {
        private readonly Subject<OrchestrationEvent> _events = new();

        public string? Call { get; private set; }

        public IObservable<OrchestrationEvent> Events => _events;

        public void Dispose() => _events.Dispose();

        Task<RunResult> IRunOrchestrator.ExecuteAsync(
            string identifier,
            string tag,
            bool reset,
            CancellationToken cancellationToken
        )
        {
            Call = $"run {identifier} {tag} reset={reset}";
            _events.OnNext(new StatusEvent("running"));
            return Task.FromResult(new RunResult(identifier, tag, "id", "name"));
        }

        Task<CommitResult> ICommitOrchestrator.ExecuteAsync(
            string containerName,
            string tag,
            bool overwrite,
            bool switchToImage,
            CancellationToken cancellationToken
        )
        {
            Call = $"commit {containerName} {tag} overwrite={overwrite} switch={switchToImage}";
            return Task.FromResult(new CommitResult("image", tag));
        }

        Task<RemoveResult> IRemoveOrchestrator.ExecuteAsync(
            string identifier,
            string? tag,
            bool recursive,
            CancellationToken cancellationToken
        )
        {
            Call = $"remove {identifier} tag={tag} recursive={recursive}";
            return Task.FromResult(new RemoveResult([]));
        }
    }
}
