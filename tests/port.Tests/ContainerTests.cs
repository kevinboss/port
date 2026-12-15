using port.Tests.Support;

namespace port.Tests;

public class ContainerTests
{
    private const string Digest =
        "sha256:0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void A_container_port_created_from_a_tag_reports_identifier_image_and_tag()
    {
        var container = TestContainers.CreatedByPort("c1", "Getting.Started", "nginx", "latest");

        Assert.Equal("Getting.Started", container.ContainerIdentifier);
        Assert.Equal("Getting.Started.latest", container.ContainerName);
        Assert.Equal("nginx", container.ImageIdentifier);
        Assert.Equal("latest", container.ImageTag);
        Assert.Equal("gettingstarted", container.TagPrefix);
    }

    [Fact]
    public void A_snapshot_container_keeps_the_prefixed_image_tag_and_the_short_container_name()
    {
        var container = TestContainers.Create(
            "c1",
            "Web.1.27-snapshot",
            "nginx:web1.27-snapshot",
            labels: new Dictionary<string, string>
            {
                [Constants.IdentifierLabel] = "Web",
                [Constants.BaseTagLabel] = "1.27",
                [Constants.TagPrefix] = "web",
            }
        );

        Assert.Equal("Web", container.ContainerIdentifier);
        Assert.Equal("nginx", container.ImageIdentifier);
        Assert.Equal("web1.27-snapshot", container.ImageTag);
        Assert.Equal("Web.1.27-snapshot", container.ContainerName);
    }

    [Fact]
    public void A_container_created_from_a_digest_takes_the_digest_from_its_label()
    {
        var container = TestContainers.Create(
            "c1",
            "Web.sha256-0123456789ab",
            "nginx",
            labels: new Dictionary<string, string>
            {
                [Constants.IdentifierLabel] = "Web",
                [Constants.BaseTagLabel] = Digest,
            }
        );

        Assert.Equal("nginx", container.ImageIdentifier);
        Assert.Equal(Digest, container.ImageTag);
        Assert.Equal("Web", container.ContainerIdentifier);
    }

    [Fact]
    public void A_compose_container_pinned_by_digest_reports_the_digest_as_tag()
    {
        var container = TestContainers.Create("c1", "project-web-1", $"nginx@{Digest}");

        Assert.Equal("nginx", container.ImageIdentifier);
        Assert.Equal(Digest, container.ImageTag);
    }

    [Fact]
    public void A_foreign_container_whose_name_does_not_carry_the_tag_has_no_tag()
    {
        var container = TestContainers.Create("c1", "cache", "redis:7");

        Assert.Equal("redis:7", container.ImageIdentifier);
        Assert.Null(container.ImageTag);
        Assert.Equal("cache", container.ContainerIdentifier);
        Assert.Equal("cache", container.ContainerName);
    }
}
