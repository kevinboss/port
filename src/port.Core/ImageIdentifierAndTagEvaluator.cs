namespace port;

public class ImageIdentifierAndTagEvaluator : IImageIdentifierAndTagEvaluator
{
    private readonly port.Config.Config _config;

    public ImageIdentifierAndTagEvaluator(port.Config.Config config)
    {
        _config = config;
    }

    public (string identifier, string tag) Evaluate(string imageIdentifier)
    {
        if (
            imageIdentifier.Contains('@')
            && ImageNameHelper.TryGetImageNameAndTag(imageIdentifier, out var identifierAndDigest)
        )
        {
            return (identifierAndDigest.imageName, identifierAndDigest.tag);
        }

        var separatorIdx = imageIdentifier.IndexOf(':');
        if (separatorIdx != -1)
        {
            return (imageIdentifier[..separatorIdx], imageIdentifier[(separatorIdx + 1)..]);
        }

        var imageConfig = _config.GetImageConfigByIdentifier(imageIdentifier);
        if (imageConfig.ImageTags.Count == 0)
        {
            throw new InvalidOperationException(
                "Given identifier has no configured tags, please manually provide the tag"
            );
        }

        if (imageConfig.ImageTags.Count > 1)
        {
            throw new InvalidOperationException(
                "Given identifier has multiple tags, please manually provide the tag"
            );
        }

        return (imageConfig.Identifier, imageConfig.ImageTags.Single());
    }
}
