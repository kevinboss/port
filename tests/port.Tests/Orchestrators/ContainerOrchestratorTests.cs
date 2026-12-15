using port.Orchestrators;
using port.Tests.Support;

namespace port.Tests.Orchestrators;

public class ContainerOrchestratorTests
{
    private const string StartCreated = $"start {FakeDocker.CreatedContainerId}";

    private readonly FakeDocker _docker = new();

    public ContainerOrchestratorTests()
    {
        _docker.AddImage("nginx", "1.27", "sha256:current");
        _docker.Containers.Add(TestContainers.CreatedByPort("web", "Web", "nginx", "1.27"));
        _docker.Containers.Add(TestContainers.CreatedByPort("db", "Db", "postgres", "17"));
    }

    private async Task<CommitResult> CommitAsync(
        string containerName,
        string tag,
        bool overwrite = false,
        bool switchToImage = false
    )
    {
        using var orchestrator = new CommitOrchestrator(
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker
        );
        return await orchestrator.ExecuteAsync(
            containerName,
            tag,
            overwrite,
            switchToImage,
            TestContext.Current.CancellationToken
        );
    }

    [Fact]
    public async Task Stop_stops_the_named_container_only()
    {
        using var orchestrator = new StopOrchestrator(_docker, _docker);

        var result = await orchestrator.ExecuteAsync(
            "Db.17",
            TestContext.Current.CancellationToken
        );

        Assert.Equal(["stop db"], _docker.Calls);
        Assert.Equal(new StopResult("db", "Db.17"), result);
    }

    [Fact]
    public async Task Stop_reports_a_container_name_that_is_not_running()
    {
        using var orchestrator = new StopOrchestrator(_docker, _docker);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            orchestrator.ExecuteAsync("Web.latest", TestContext.Current.CancellationToken)
        );

        Assert.Contains("'Web.latest'", exception.Message, StringComparison.Ordinal);
        Assert.Empty(_docker.Calls);
    }

    [Fact]
    public async Task Reset_removes_the_container_and_starts_a_fresh_one_under_the_same_name()
    {
        using var orchestrator = new ResetOrchestrator(_docker, _docker, _docker, _docker);

        var result = await orchestrator.ExecuteAsync(
            "Web.1.27",
            TestContext.Current.CancellationToken
        );

        Assert.Equal(["remove web", "recreate web", StartCreated], _docker.Calls);
        Assert.Equal(new ResetResult(FakeDocker.CreatedContainerId, "Web.1.27"), result);
    }

    [Fact]
    public async Task Commit_names_the_snapshot_after_prefix_base_tag_and_given_tag()
    {
        var result = await CommitAsync("Web.1.27", "clean");

        Assert.Equal(new CommitResult("nginx", "web1.27-clean"), result);
        Assert.Equal(["commit web as nginx:web1.27-clean"], _docker.Calls);
    }

    [Fact]
    public async Task Commit_with_switch_moves_over_to_a_container_of_the_snapshot()
    {
        await CommitAsync("Web.1.27", "clean", switchToImage: true);

        Assert.Equal(
            [
                "commit web as nginx:web1.27-clean",
                "stop web",
                "create like web from tag web1.27-clean",
                StartCreated,
            ],
            _docker.Calls
        );
    }

    [Fact]
    public async Task Commit_with_overwrite_reuses_the_tag_and_replaces_the_container()
    {
        _docker.Containers.Add(
            TestContainers.Create(
                "snapshot",
                "Web.1.27-clean",
                "nginx:web1.27-clean",
                labels: new Dictionary<string, string>
                {
                    [Constants.IdentifierLabel] = "Web",
                    [Constants.BaseTagLabel] = "1.27",
                    [Constants.TagPrefix] = "web",
                }
            )
        );

        var result = await CommitAsync("Web.1.27-clean", "ignored", overwrite: true);

        Assert.Equal(new CommitResult("nginx", "web1.27-clean"), result);
        Assert.Equal(
            [
                "commit snapshot as nginx:web1.27-clean",
                "remove snapshot",
                "create like snapshot from tag web1.27-clean",
                StartCreated,
            ],
            _docker.Calls
        );
    }

    [Fact]
    public async Task Commit_fails_when_the_image_of_the_container_cannot_be_determined()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            CommitAsync("Db.17", "clean")
        );

        Assert.Contains(
            "Unable to determine image name",
            exception.Message,
            StringComparison.Ordinal
        );
        Assert.Empty(_docker.Calls);
    }
}
