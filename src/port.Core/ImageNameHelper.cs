namespace port;

public static class ImageNameHelper
{
    private const string TagSeparator = ":";
    private const string DigestSeparator = "@";
    private const int ShortDigestLength = 12;

    public static (string imageName, string? tag) GetImageNameAndTag(string imageName)
    {
        if (!TryGetImageNameAndTag(imageName, out var result))
        {
            throw new ArgumentException(
                $"Does not contain tag separator {TagSeparator}",
                nameof(imageName)
            );
        }

        return result;
    }

    public static bool TryGetImageNameAndTag(
        string imageName,
        out (string imageName, string tag) nameAndTag
    )
    {
        var (nameAndTagPart, digest) = SplitOnDigest(imageName);
        var (name, tag) = SplitOnTag(nameAndTagPart);
        var resolvedTag = digest ?? tag;
        nameAndTag = (name, resolvedTag ?? string.Empty);
        return resolvedTag != null;
    }

    private static (string nameAndTag, string? digest) SplitOnDigest(string reference)
    {
        var digestIdx = reference.IndexOf(DigestSeparator, StringComparison.Ordinal);
        return digestIdx < 0
            ? (reference, null)
            : (reference[..digestIdx], reference[(digestIdx + 1)..]);
    }

    private static (string name, string? tag) SplitOnTag(string nameAndTag)
    {
        var tagIdx = nameAndTag.LastIndexOf(TagSeparator, StringComparison.Ordinal);
        var hasTag = tagIdx > 0 && !nameAndTag[tagIdx..].Contains('/');
        return hasTag ? (nameAndTag[..tagIdx], nameAndTag[(tagIdx + 1)..]) : (nameAndTag, null);
    }

    public static string BuildImageName(string imageName, string? tag = null)
    {
        if (tag == null)
            return imageName;

        // Digests use @ separator, tags use : separator
        var separator = IsDigest(tag) ? DigestSeparator : TagSeparator;
        return $"{imageName}{separator}{tag}";
    }

    public static bool IsDigest(string tag) =>
        tag.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
        || tag.StartsWith("sha512:", StringComparison.OrdinalIgnoreCase);

    public static string SanitizeTag(string tag)
    {
        if (!IsDigest(tag))
            return tag.Replace(':', '-');

        var idx = tag.IndexOf(TagSeparator, StringComparison.Ordinal);
        var hash = tag[(idx + 1)..];
        return $"{tag[..idx]}-{hash[..Math.Min(ShortDigestLength, hash.Length)]}";
    }
}
