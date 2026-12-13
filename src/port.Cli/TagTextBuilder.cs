using System.Globalization;
using System.Text;
using Spectre.Console;

namespace port;

public static class TagTextBuilder
{
    public static (int first, int second) GetLengths(
        IEnumerable<(string identifier, Image image)> entries
    )
    {
        var first = 0;
        var second = 0;
        foreach (var (identifier, image) in entries)
        {
            var f = BuildFirstLine(identifier, image).RemoveMarkup().Length;
            if (first < f)
                first = f;
            var s = BuildSecondLine(image).RemoveMarkup().Length;
            if (second < s)
                second = s;
        }

        return (first, second);
    }

    public static string BuildTagText(
        string identifier,
        Image image,
        (int first, int second) lengths
    )
    {
        var sb = new StringBuilder();
        sb.Append(image.Running ? "[green]\u25a0[/] " : "[red]\u25a0[/] ");

        var firstLine = BuildFirstLine(identifier, image);
        sb.Append(
            firstLine.PadRight(lengths.first + firstLine.Length - firstLine.RemoveMarkup().Length)
        );
        var secondLine = BuildSecondLine(image);
        if (!string.IsNullOrWhiteSpace(secondLine))
        {
            AddSeparator(sb);
            sb.Append("[dim]");
            sb.Append(
                CultureInfo.CurrentCulture,
                $"{secondLine.PadRight(lengths.second + secondLine.Length - secondLine.RemoveMarkup().Length)}"
            );
            sb.Append("[/]");
        }

        var thirdLine = BuildThirdLine(image);
        if (!string.IsNullOrWhiteSpace(thirdLine))
        {
            AddSeparator(sb);
            sb.Append("[dim]");
            sb.Append(CultureInfo.CurrentCulture, $"{thirdLine}");
            sb.Append("[/]");
        }

        return sb.ToString();
    }

    private static string BuildFirstLine(string identifier, Image image)
    {
        var sb = new StringBuilder();
        sb.Append(CultureInfo.CurrentCulture, $"[grey78]{identifier}[/]:");
        var imageTag = image.Tag;
        var tagPrefix = image.GetLabel(Constants.TagPrefix);
        if (
            tagPrefix is not null
            && imageTag?.StartsWith(tagPrefix, StringComparison.Ordinal) == true
        )
            imageTag = imageTag[tagPrefix.Length..];
        if (image.OriginalTag != null && imageTag != null && ImageNameHelper.IsDigest(imageTag))
            sb.Append(
                CultureInfo.CurrentCulture,
                $"[white]{image.OriginalTag}:{TruncateDigest(imageTag)}[/]"
            );
        else
            sb.Append(
                CultureInfo.CurrentCulture,
                $"[white]{TruncateDigest(imageTag) ?? "<none>".EscapeMarkup()}[/]"
            );

        return sb.ToString();
    }

    private static string BuildSecondLine(Image image)
    {
        var sb = new StringBuilder();
        var imageCreated = image.Created?.ToLocalTime();
        switch (image.IsSnapshot)
        {
            case false when image.Existing:
                sb.Append(
                    CultureInfo.CurrentCulture,
                    $"[white]Image: {imageCreated?.ToString(CultureInfo.CurrentCulture)}[/]"
                );
                break;
            case true:
                sb.Append(
                    CultureInfo.CurrentCulture,
                    $"[white]Image: {imageCreated?.ToString(CultureInfo.CurrentCulture)}"
                );
                if (image.Parent != null)
                {
                    var imageTag = image.Parent.Tag;
                    var tagPrefix = image.Parent.GetLabel(Constants.TagPrefix);
                    if (
                        tagPrefix is not null
                        && imageTag?.StartsWith(tagPrefix, StringComparison.Ordinal) == true
                    )
                        imageTag = imageTag[tagPrefix.Length..];
                    sb.Append(
                        CultureInfo.CurrentCulture,
                        $" based on {imageTag ?? "[orange3]untagged image[/]"}"
                    );
                }
                else
                    sb.Append(" based on [red]unknown image[/]");

                sb.Append("[/]");
                break;
        }

        return sb.ToString();
    }

    private static string BuildThirdLine(Image image)
    {
        var sb = new StringBuilder();
        foreach (var container in image.Containers)
        {
            sb.Append(
                CultureInfo.CurrentCulture,
                $"Container: {container.Created.ToLocalTime().ToString(CultureInfo.CurrentCulture)}"
            );
        }

        return sb.ToString();
    }

    private static void AddSeparator(StringBuilder sb)
    {
        sb.Append("[dim] | [/]");
    }

    private static string? TruncateDigest(string? tag)
    {
        if (tag == null)
            return null;
        if (!ImageNameHelper.IsDigest(tag))
            return tag;

        var colonIndex = tag.IndexOf(':');
        if (colonIndex < 0)
            return tag;

        var algorithm = tag[..colonIndex];
        var hash = tag[(colonIndex + 1)..];
        return hash.Length > 12 ? $"{algorithm}:{hash[..12]}..." : tag;
    }
}
