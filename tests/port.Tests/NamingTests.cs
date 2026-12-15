namespace port.Tests;

public class NamingTests
{
    [Theory]
    [InlineData("nginx:alpine", "nginx", "alpine")]
    [InlineData("registry.local:5000/team/app:1.2", "registry.local:5000/team/app", "1.2")]
    [InlineData("nginx@sha256:0123abcd", "nginx", "sha256:0123abcd")]
    [InlineData("nginx:alpine@sha256:0123abcd", "nginx", "sha256:0123abcd")]
    [InlineData("registry:5000/app@sha256:0123abcd", "registry:5000/app", "sha256:0123abcd")]
    [InlineData("registry:5000/app:1.2@sha256:0123abcd", "registry:5000/app", "sha256:0123abcd")]
    public void Splits_an_image_reference_into_name_and_tag_or_digest(
        string reference,
        string expectedName,
        string expectedTag
    )
    {
        Assert.True(ImageNameHelper.TryGetImageNameAndTag(reference, out var nameAndTag));
        Assert.Equal((expectedName, expectedTag), nameAndTag);
    }

    [Fact]
    public void An_image_reference_without_tag_is_not_split()
    {
        Assert.False(ImageNameHelper.TryGetImageNameAndTag("nginx", out _));
        Assert.Throws<ArgumentException>(() => ImageNameHelper.GetImageNameAndTag("nginx"));
    }

    [Fact]
    public void A_registry_port_is_not_taken_for_a_tag()
    {
        Assert.False(ImageNameHelper.TryGetImageNameAndTag("registry:5000/app", out _));
    }

    [Theory]
    [InlineData("nginx", null, "nginx")]
    [InlineData("nginx", "alpine", "nginx:alpine")]
    [InlineData("nginx", "sha256:0123abcd", "nginx@sha256:0123abcd")]
    [InlineData("nginx", "SHA512:0123abcd", "nginx@SHA512:0123abcd")]
    public void Builds_an_image_reference_with_the_separator_the_tag_needs(
        string name,
        string? tag,
        string expected
    )
    {
        Assert.Equal(expected, ImageNameHelper.BuildImageName(name, tag));
    }

    [Theory]
    [InlineData("nginx", "alpine")]
    [InlineData("registry.local:5000/team/app", "1.2")]
    [InlineData("nginx", "sha256:0123abcd")]
    public void A_built_image_reference_splits_back_into_its_parts(string name, string tag)
    {
        var reference = ImageNameHelper.BuildImageName(name, tag);

        Assert.Equal((name, tag), ImageNameHelper.GetImageNameAndTag(reference));
    }

    [Theory]
    [InlineData("alpine", "alpine")]
    [InlineData("sha256:0123456789abcdef0123456789abcdef", "sha256-0123456789ab")]
    [InlineData("sha256:0123", "sha256-0123")]
    [InlineData("odd:tag", "odd-tag")]
    public void Sanitises_a_tag_for_use_in_a_container_name(string tag, string expected)
    {
        Assert.Equal(expected, ImageNameHelper.SanitizeTag(tag));
    }

    [Fact]
    public void A_container_name_joins_identifier_and_sanitised_tag()
    {
        Assert.Equal("Web.latest", ContainerNameHelper.BuildContainerName("Web", "latest"));
        Assert.Equal(
            "Web.sha256-0123456789ab",
            ContainerNameHelper.BuildContainerName("Web", "sha256:0123456789abcdef")
        );
    }

    [Fact]
    public void A_container_name_splits_at_the_last_dot_without_a_tag_prefix()
    {
        Assert.True(
            ContainerNameHelper.TryGetContainerNameAndTag(
                "Getting.Started.latest",
                null,
                out var nameAndTag
            )
        );
        Assert.Equal(("Getting.Started", "latest"), nameAndTag);
    }

    [Fact]
    public void A_tag_prefix_keeps_dots_inside_the_tag_together()
    {
        Assert.True(
            ContainerNameHelper.TryGetContainerNameAndTag(
                "Web.web1.27-snapshot",
                "web",
                out var nameAndTag
            )
        );
        Assert.Equal(("Web", "web1.27-snapshot"), nameAndTag);
    }

    [Fact]
    public void A_container_name_without_separator_is_not_split()
    {
        Assert.False(ContainerNameHelper.TryGetContainerNameAndTag("cache", null, out _));
    }

    [Theory]
    [InlineData("Getting.Started", "gettingstarted")]
    [InlineData("My App/1", "myapp1")]
    [InlineData("web_api-2", "web_api-2")]
    public void The_tag_prefix_is_the_lower_cased_identifier_without_special_characters(
        string identifier,
        string expected
    )
    {
        Assert.Equal(expected, TagPrefixHelper.GetTagPrefix(identifier));
    }
}
