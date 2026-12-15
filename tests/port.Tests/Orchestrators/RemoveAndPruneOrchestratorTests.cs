using port.Orchestrators;
using port.Tests.Support;

namespace port.Tests.Orchestrators;

public class RemoveAndPruneOrchestratorTests
{
    private const string PinnedDigest = "sha256:pinned";

    private readonly FakeDocker _docker = new();
    private readonly port.Config.Config _config = new()
    {
        ImageConfigs =
        [
            new()
            {
                Identifier = "Web",
                ImageName = "nginx",
                ImageTags = ["1.27", PinnedDigest],
            },
        ],
    };

    private async Task<RemoveResult> RemoveAsync(string? tag, bool recursive)
    {
        using var orchestrator = new RemoveOrchestrator(_config, _docker, _docker, _docker);
        return await orchestrator.ExecuteAsync(
            "Web",
            tag,
            recursive,
            TestContext.Current.CancellationToken
        );
    }

    private async Task<PruneResult> PruneAsync(string? identifier)
    {
        using var orchestrator = new PruneOrchestrator(_docker, _docker, _config);
        return await orchestrator.ExecuteAsync(identifier, TestContext.Current.CancellationToken);
    }

    private void AddSnapshotChain()
    {
        _docker.ImageIds["nginx:1.27"] = ["root"];
        _docker.ImageParents.AddRange([
            ("child", "root"),
            ("grandchild", "child"),
            ("unrelated", "other"),
        ]);
    }

    [Fact]
    public async Task Removes_an_image_without_snapshots()
    {
        _docker.ImageIds["nginx:1.27"] = ["root"];
        _docker.ImageParents.Add(("unrelated", "other"));

        var result = await RemoveAsync("1.27", recursive: false);

        Assert.Equal(["remove image root"], _docker.Calls);
        Assert.Equal("root", Assert.Single(result.Removals).ImageId);
    }

    [Fact]
    public async Task Refuses_to_remove_an_image_with_snapshots_unless_recursive()
    {
        AddSnapshotChain();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            RemoveAsync("1.27", recursive: false)
        );

        Assert.Contains("recursive", exception.Message, StringComparison.Ordinal);
        Assert.Empty(_docker.Calls);
    }

    [Fact]
    public async Task Recursive_removal_deletes_snapshots_before_the_images_they_are_based_on()
    {
        AddSnapshotChain();

        await RemoveAsync("1.27", recursive: true);

        Assert.Equal(
            ["remove image grandchild", "remove image child", "remove image root"],
            _docker.Calls
        );
    }

    [Fact]
    public async Task A_snapshot_tag_is_looked_up_with_the_tag_prefix()
    {
        _docker.ImageIds["nginx:web1.27-snapshot"] = ["snapshot"];

        await RemoveAsync("1.27-snapshot", recursive: false);

        Assert.Equal(["remove image snapshot"], _docker.Calls);
    }

    [Fact]
    public async Task Removing_an_image_that_is_not_there_fails()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            RemoveAsync("1.27", recursive: true)
        );

        Assert.Equal("No images to remove found", exception.Message);
    }

    private void AddImageGroups()
    {
        var web = new ImageGroup("Web");
        web.AddImage(FakeDocker.NewImage("nginx", "1.27", "tagged"));
        web.AddImage(FakeDocker.NewImage("nginx", "sha256:dangling", "dangling"));
        web.AddImage(FakeDocker.NewImage("nginx", PinnedDigest, "pinned"));
        web.AddImage(FakeDocker.NewImage("nginx", null, "untagged"));
        var missing = FakeDocker.NewImage("nginx", "sha256:missing", "missing");
        missing.Existing = false;
        web.AddImage(missing);
        var db = new ImageGroup("Db");
        db.AddImage(FakeDocker.NewImage("postgres", "sha256:other", "other-dangling"));
        _docker.ImageGroups.AddRange([web, db]);
    }

    [Fact]
    public async Task Prune_removes_digest_only_images_but_keeps_digests_pinned_in_the_config()
    {
        AddImageGroups();

        var result = await PruneAsync(null);

        Assert.Equal(["remove image dangling", "remove image other-dangling"], _docker.Calls);
        Assert.Equal(2, result.Removals.Count);
    }

    [Fact]
    public async Task Prune_can_be_limited_to_one_identifier()
    {
        AddImageGroups();

        await PruneAsync("Db");

        Assert.Equal(["remove image other-dangling"], _docker.Calls);
    }

    [Fact]
    public async Task Prune_does_nothing_when_no_image_qualifies()
    {
        var web = new ImageGroup("Web");
        web.AddImage(FakeDocker.NewImage("nginx", "1.27", "tagged"));
        _docker.ImageGroups.Add(web);

        var result = await PruneAsync(null);

        Assert.Empty(result.Removals);
        Assert.Empty(_docker.Calls);
    }
}
