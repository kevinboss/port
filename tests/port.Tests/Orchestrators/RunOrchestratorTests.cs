using port.Orchestrators;
using port.Tests.Support;

namespace port.Tests.Orchestrators;

public sealed class RunOrchestratorTests : IDisposable
{
    private const string Create = "create Web from nginx:1.27 ports [8080:80] env [MODE=dev]";
    private const string StartCreated = $"start {FakeDocker.CreatedContainerId}";

    private readonly FakeDocker _docker = new();
    private readonly RunOrchestrator _orchestrator;

    public RunOrchestratorTests()
    {
        var config = new port.Config.Config
        {
            ImageConfigs =
            [
                new()
                {
                    Identifier = "Web",
                    ImageName = "nginx",
                    ImageTags = ["1.27"],
                    Ports = ["8080:80"],
                    Environment = ["MODE=dev"],
                },
            ],
        };
        _orchestrator = new RunOrchestrator(
            config,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker,
            _docker
        );
    }

    public void Dispose() => _orchestrator.Dispose();

    private Task<RunResult> RunAsync(string tag = "1.27", bool reset = false) =>
        _orchestrator.ExecuteAsync("Web", tag, reset, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Creates_and_starts_a_container_from_a_local_image()
    {
        _docker.AddImage("nginx", "1.27", "sha256:current");

        var result = await RunAsync();

        Assert.Equal([Create, StartCreated], _docker.Calls);
        Assert.Equal(
            new RunResult("Web", "1.27", FakeDocker.CreatedContainerId, "Web.1.27"),
            result
        );
    }

    [Fact]
    public async Task Pulls_the_image_first_when_it_is_not_local()
    {
        _docker.ImagesAvailableAfterPull["nginx:1.27"] = FakeDocker.NewImage(
            "nginx",
            "1.27",
            "sha256:current"
        );

        await RunAsync();

        Assert.Equal(["pull nginx:1.27", Create, StartCreated], _docker.Calls);
    }

    [Fact]
    public async Task Restarts_the_existing_container_when_its_image_is_unchanged()
    {
        _docker.AddImage("nginx", "1.27", "sha256:current");
        _docker.Containers.Add(
            TestContainers.CreatedByPort("c1", "Web", "nginx", "1.27", "sha256:current")
        );

        var result = await RunAsync();

        Assert.Equal(["start c1"], _docker.Calls);
        Assert.Equal("c1", result.ContainerId);
    }

    [Fact]
    public async Task Sets_the_old_container_aside_when_the_image_behind_the_tag_changed()
    {
        _docker.AddImage("nginx", "1.27", "sha256:current");
        _docker.Containers.Add(
            TestContainers.CreatedByPort("c1", "Web", "nginx", "1.27", "sha256:0123456789abcdef")
        );

        var result = await RunAsync();

        Assert.Equal(
            ["stop c1", "rename c1 to Web.sha256-0123456789ab", Create, StartCreated],
            _docker.Calls
        );
        Assert.Equal(FakeDocker.CreatedContainerId, result.ContainerId);
    }

    [Fact]
    public async Task Reset_replaces_the_existing_container()
    {
        _docker.AddImage("nginx", "1.27", "sha256:current");
        _docker.Containers.Add(
            TestContainers.CreatedByPort("c1", "Web", "nginx", "1.27", "sha256:current")
        );

        await RunAsync(reset: true);

        Assert.Equal(["remove c1", Create, StartCreated], _docker.Calls);
    }

    [Fact]
    public async Task Stops_only_the_running_containers_that_hold_a_configured_host_port()
    {
        _docker.AddImage("nginx", "1.27", "sha256:current");
        _docker.Containers.Add(
            TestContainers.CreatedByPort("blocking", "Other", "httpd", "2", hostPorts: ["8080"])
        );
        _docker.Containers.Add(
            TestContainers.CreatedByPort("unrelated", "Db", "postgres", "17", hostPorts: ["5432"])
        );

        await RunAsync();

        Assert.Equal(["stop blocking", Create, StartCreated], _docker.Calls);
    }

    [Fact]
    public async Task A_snapshot_tag_is_resolved_through_the_tag_prefix()
    {
        _docker.AddImage(
            "nginx",
            "web1.27-snapshot",
            "sha256:snapshot",
            new Dictionary<string, string> { [Constants.TagPrefix] = "web" }
        );

        var result = await RunAsync("1.27-snapshot");

        Assert.Equal(
            ["create Web from nginx:web1.27-snapshot ports [8080:80] env [MODE=dev]", StartCreated],
            _docker.Calls
        );
        Assert.Equal("Web.1.27-snapshot", result.ContainerName);
    }

    [Fact]
    public async Task An_unknown_identifier_fails_before_anything_is_touched()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _orchestrator.ExecuteAsync(
                "Missing",
                "1.27",
                false,
                TestContext.Current.CancellationToken
            )
        );

        Assert.Empty(_docker.Calls);
    }
}
