using Spectre.Console;

namespace port.Tests;

public class TagTextBuilderTests
{
    private static string Render(string identifier, Image image) =>
        TagTextBuilder
            .BuildTagText(identifier, image, TagTextBuilder.GetLengths([(identifier, image)]))
            .RemoveMarkup();

    [Fact]
    public void A_snapshot_is_shown_without_its_tag_prefix_and_names_its_base()
    {
        var labels = new Dictionary<string, string> { [Constants.TagPrefix] = "web" };
        var image = new Image(labels)
        {
            Name = "nginx",
            Tag = "web1.27-snapshot",
            IsSnapshot = true,
            Existing = true,
            Parent = new Image(null) { Name = "nginx", Tag = "1.27" },
        };

        var text = Render("Web", image);

        Assert.Contains("Web:1.27-snapshot", text, StringComparison.Ordinal);
        Assert.Contains("based on 1.27", text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_digest_is_shortened_and_shown_after_the_tag_it_came_from()
    {
        var image = new Image(null)
        {
            Name = "nginx",
            Tag = "sha256:0123456789abcdef0123456789abcdef",
            OriginalTag = "latest",
            Existing = true,
        };

        var text = Render("Web", image);

        Assert.Contains("Web:latest:sha256:0123456789ab...", text, StringComparison.Ordinal);
        Assert.DoesNotContain("0123456789abc", text, StringComparison.Ordinal);
    }

    [Fact]
    public void An_untagged_image_is_shown_as_none()
    {
        var text = Render("Web", new Image(null) { Name = "nginx", Existing = true });

        Assert.Contains("Web:<none>", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Entries_are_padded_to_the_longest_first_column()
    {
        var shortTag = new Image(null) { Name = "nginx", Tag = "1" };
        var longTag = new Image(null) { Name = "nginx", Tag = "1.27-alpine" };
        var lengths = TagTextBuilder.GetLengths([("Web", shortTag), ("Web", longTag)]);

        var shortText = TagTextBuilder.BuildTagText("Web", shortTag, lengths).RemoveMarkup();
        var longText = TagTextBuilder.BuildTagText("Web", longTag, lengths).RemoveMarkup();

        Assert.Equal(longText.Length, shortText.Length);
    }
}
