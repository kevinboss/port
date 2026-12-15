namespace port.Tests;

public class ImageIdentifierAndTagEvaluatorTests
{
    private readonly ImageIdentifierAndTagEvaluator _evaluator = new(
        new port.Config.Config
        {
            ImageConfigs =
            [
                new()
                {
                    Identifier = "Single",
                    ImageName = "single",
                    ImageTags = ["1.0"],
                },
                new()
                {
                    Identifier = "Multi",
                    ImageName = "multi",
                    ImageTags = ["1.0", "2.0"],
                },
                new() { Identifier = "Untagged", ImageName = "untagged" },
            ],
        }
    );

    [Fact]
    public void An_explicit_tag_is_taken_as_given()
    {
        Assert.Equal(("Multi", "2.0"), _evaluator.Evaluate("Multi:2.0"));
    }

    [Fact]
    public void An_explicit_tag_needs_no_config_entry()
    {
        Assert.Equal(("Unknown", "snapshot"), _evaluator.Evaluate("Unknown:snapshot"));
    }

    [Fact]
    public void A_digest_is_returned_as_the_tag()
    {
        Assert.Equal(("Single", "sha256:0123abcd"), _evaluator.Evaluate("Single@sha256:0123abcd"));
    }

    [Fact]
    public void A_bare_identifier_uses_its_only_configured_tag()
    {
        Assert.Equal(("Single", "1.0"), _evaluator.Evaluate("Single"));
    }

    [Fact]
    public void A_bare_identifier_with_several_tags_asks_for_the_tag()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _evaluator.Evaluate("Multi")
        );

        Assert.Contains("multiple tags", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_bare_identifier_without_tags_asks_for_the_tag()
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            _evaluator.Evaluate("Untagged")
        );

        Assert.Contains("no configured tags", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_bare_unknown_identifier_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => _evaluator.Evaluate("Unknown"));
    }
}
