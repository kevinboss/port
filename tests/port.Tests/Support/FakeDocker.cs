using System.Reactive.Linq;
using port.Commands.Commit;
using port.Orchestrators;

namespace port.Tests.Support;

internal sealed class FakeDocker
    : IGetImageQuery,
        IGetImageIdQuery,
        IAllImagesQuery,
        IGetContainersQuery,
        IGetRunningContainersQuery,
        IGetDigestsByIdQuery,
        ICreateImageCommand,
        ICreateImageFromContainerCommand,
        ICreateContainerCommand,
        IRunContainerCommand,
        IStopContainerCommand,
        IStopAndRemoveContainerCommand,
        IRenameContainerCommand,
        IRemoveImagesCommand
{
    public const string CreatedContainerId = "created";

    public List<string> Calls { get; } = [];
    public Dictionary<string, Image> Images { get; } = [];
    public Dictionary<string, Image> ImagesAvailableAfterPull { get; } = [];
    public Dictionary<string, string[]> ImageIds { get; } = [];
    public List<(string Id, string ParentId)> ImageParents { get; } = [];
    public List<ImageGroup> ImageGroups { get; } = [];
    public List<Container> Containers { get; } = [];

    public void AddImage(
        string name,
        string tag,
        string id,
        Dictionary<string, string>? labels = null
    ) => Images[ImageNameHelper.BuildImageName(name, tag)] = NewImage(name, tag, id, labels);

    public static Image NewImage(
        string name,
        string? tag,
        string id,
        Dictionary<string, string>? labels = null
    ) =>
        new(labels)
        {
            Name = name,
            Tag = tag,
            Id = id,
            Existing = true,
        };

    Task<Image?> IGetImageQuery.QueryAsync(
        string imageName,
        string? tag,
        CancellationToken cancellationToken
    ) => Task.FromResult(Images.GetValueOrDefault(ImageNameHelper.BuildImageName(imageName, tag)));

    Task<IEnumerable<string>> IGetImageIdQuery.QueryAsync(
        string imageName,
        string? tag,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<IEnumerable<string>>(
            ImageIds.GetValueOrDefault(ImageNameHelper.BuildImageName(imageName, tag), [])
        );

    IAsyncEnumerable<ImageGroup> IAllImagesQuery.QueryAsync(CancellationToken cancellationToken) =>
        ImageGroups.ToAsyncEnumerable();

    IAsyncEnumerable<(string Id, string ParentId)> IAllImagesQuery.QueryAllImagesWithParentAsync(
        CancellationToken cancellationToken
    ) => ImageParents.ToAsyncEnumerable();

    Task<List<Image>> IAllImagesQuery.QueryByImageConfigAsync(
        port.Config.Config.ImageConfig imageConfig,
        CancellationToken cancellationToken
    ) => throw new NotSupportedException();

    IAsyncEnumerable<Container> IGetContainersQuery.QueryRunningAsync(
        CancellationToken cancellationToken
    ) => Containers.Where(c => c.Running).ToAsyncEnumerable();

    IAsyncEnumerable<Container> IGetContainersQuery.QueryByContainerIdentifierAndTagAsync(
        string containerIdentifier,
        string? tag,
        CancellationToken cancellationToken
    ) =>
        Containers
            .Where(c => c.ContainerIdentifier == containerIdentifier && c.ContainerTag == tag)
            .ToAsyncEnumerable();

    IAsyncEnumerable<Container> IGetContainersQuery.QueryByImageIdAsync(
        string imageId,
        CancellationToken cancellationToken
    ) => Containers.Where(c => c.ImageId == imageId).ToAsyncEnumerable();

    IAsyncEnumerable<Container> IGetContainersQuery.QueryByContainerNameAsync(
        string containerName,
        CancellationToken cancellationToken
    ) => Containers.Where(c => c.ContainerName == containerName).ToAsyncEnumerable();

    IAsyncEnumerable<Container> IGetRunningContainersQuery.QueryAsync(
        CancellationToken cancellationToken
    ) => Containers.Where(c => c.Running).ToAsyncEnumerable();

    Task<IList<string>?> IGetDigestsByIdQuery.QueryAsync(
        string imageId,
        CancellationToken cancellationToken
    ) => Task.FromResult<IList<string>?>(null);

    IObservable<Progress> ICreateImageCommand.ProgressObservable => Observable.Empty<Progress>();

    Task ICreateImageCommand.ExecuteAsync(
        string imageName,
        string? tag,
        CancellationToken cancellationToken
    )
    {
        var reference = ImageNameHelper.BuildImageName(imageName, tag);
        Calls.Add($"pull {reference}");
        if (ImagesAvailableAfterPull.TryGetValue(reference, out var image))
            Images[reference] = image;
        return Task.CompletedTask;
    }

    Task<string> ICreateImageFromContainerCommand.ExecuteAsync(
        Container container,
        string imageName,
        string tagPrefix,
        string newTag,
        CancellationToken cancellationToken
    )
    {
        Calls.Add($"commit {container.Id} as {imageName}:{newTag}");
        return Task.FromResult(newTag);
    }

    Task<string> ICreateContainerCommand.ExecuteAsync(
        string containerIdentifier,
        string imageIdentifier,
        string? tagPrefix,
        string? tag,
        IEnumerable<string> ports,
        IList<string> environment,
        CancellationToken cancellationToken
    )
    {
        Calls.Add(
            $"create {containerIdentifier} from {imageIdentifier}:{tag} ports [{string.Join(",", ports)}] env [{string.Join(",", environment)}]"
        );
        return Task.FromResult(CreatedContainerId);
    }

    Task<string> ICreateContainerCommand.ExecuteAsync(
        Container container,
        string tagPrefix,
        string newTag,
        CancellationToken cancellationToken
    )
    {
        Calls.Add($"create like {container.Id} from tag {newTag}");
        return Task.FromResult(CreatedContainerId);
    }

    Task<string> ICreateContainerCommand.ExecuteAsync(
        Container container,
        CancellationToken cancellationToken
    )
    {
        Calls.Add($"recreate {container.Id}");
        return Task.FromResult(CreatedContainerId);
    }

    Task IRunContainerCommand.ExecuteAsync(string id, CancellationToken cancellationToken) =>
        Record($"start {id}");

    Task IRunContainerCommand.ExecuteAsync(
        Container container,
        CancellationToken cancellationToken
    ) => Record($"start {container.Id}");

    Task IStopContainerCommand.ExecuteAsync(
        string containerId,
        CancellationToken cancellationToken
    ) => Record($"stop {containerId}");

    Task IStopAndRemoveContainerCommand.ExecuteAsync(
        string containerId,
        CancellationToken cancellationToken
    ) => Record($"remove {containerId}");

    Task IRenameContainerCommand.ExecuteAsync(
        string containerId,
        string newName,
        CancellationToken cancellationToken
    ) => Record($"rename {containerId} to {newName}");

    Task<List<ImageRemovalResult>> IRemoveImagesCommand.ExecuteAsync(
        List<string> imageIds,
        IObserver<OrchestrationEvent>? events,
        CancellationToken cancellationToken
    )
    {
        Calls.AddRange(imageIds.Select(id => $"remove image {id}"));
        return Task.FromResult(imageIds.Select(id => new ImageRemovalResult(id, true)).ToList());
    }

    private Task Record(string call)
    {
        Calls.Add(call);
        return Task.CompletedTask;
    }
}
