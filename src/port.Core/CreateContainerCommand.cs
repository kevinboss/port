using Docker.DotNet;
using Docker.DotNet.Models;

namespace port;

public class CreateContainerCommand : ICreateContainerCommand
{
    private const string PortSeparator = ":";
    private readonly IDockerClient _dockerClient;
    private readonly IGetImageQuery _getImageQuery;

    public CreateContainerCommand(IDockerClient dockerClient, IGetImageQuery getImageQuery)
    {
        _dockerClient = dockerClient;
        _getImageQuery = getImageQuery;
    }

    public async Task<string> ExecuteAsync(
        string containerIdentifier,
        string imageIdentifier,
        string? tagPrefix,
        string? tag,
        IEnumerable<string> ports,
        IList<string> environment,
        CancellationToken cancellationToken
    )
    {
        var portBindings = ports
            .Select(e => e.Split(PortSeparator))
            .ToDictionary(e => e[1], e => (IList<PortBinding>)CreateHostPortList(e[0]));
        var containerName = ContainerNameHelper.BuildContainerName(
            containerIdentifier,
            tagPrefix is not null && tag?.StartsWith(tagPrefix, StringComparison.Ordinal) == true
                ? tag[tagPrefix.Length..]
                : tag
        );
        var image = await _getImageQuery.QueryAsync(imageIdentifier, tag, cancellationToken);
        var baseTag = image?.GetLabel(Constants.BaseTagLabel) ?? image?.BaseImage?.Tag ?? tag;
        var labels = new Dictionary<string, string>
        {
            { Constants.IdentifierLabel, containerIdentifier },
        };
        if (baseTag is not null)
            labels.Add(Constants.BaseTagLabel, baseTag);
        if (tagPrefix is not null)
            labels.Add(Constants.TagPrefix, tagPrefix);
        var createContainerResponse = await _dockerClient.Containers.CreateContainerAsync(
            new CreateContainerParameters
            {
                Name = containerName,
                Image = ImageNameHelper.BuildImageName(imageIdentifier, tag),
                Env = environment,
                HostConfig = new HostConfig { PortBindings = portBindings },
                ExposedPorts = portBindings.Keys.ToDictionary(port => port, _ => new EmptyStruct()),
                Labels = labels,
            },
            cancellationToken
        );
        return createContainerResponse.ID;
    }

    public async Task<string> ExecuteAsync(
        Container container,
        string tagPrefix,
        string newTag,
        CancellationToken cancellationToken
    )
    {
        var portBindings = container.PortBindings;
        var environment = container.Environment;
        var containerName = ContainerNameHelper.BuildContainerName(
            container.ContainerIdentifier,
            newTag.StartsWith(tagPrefix, StringComparison.Ordinal)
                ? newTag[tagPrefix.Length..]
                : newTag
        );
        var labels = new Dictionary<string, string>();
        var identifier = container.GetLabel(Constants.IdentifierLabel);
        if (identifier is not null)
            labels.Add(Constants.IdentifierLabel, identifier);
        var baseTag = container.GetLabel(Constants.BaseTagLabel);
        if (baseTag is not null)
            labels.Add(Constants.BaseTagLabel, baseTag);
        var createContainerResponse = await _dockerClient.Containers.CreateContainerAsync(
            new CreateContainerParameters
            {
                Name = containerName,
                Image = ImageNameHelper.BuildImageName(container.ImageIdentifier, newTag),
                HostConfig = new HostConfig { PortBindings = portBindings },
                Env = environment,
                ExposedPorts = portBindings.Keys.ToDictionary(port => port, _ => new EmptyStruct()),
                Labels = labels,
            },
            cancellationToken
        );
        return createContainerResponse.ID;
    }

    public async Task<string> ExecuteAsync(Container container, CancellationToken cancellationToken)
    {
        var portBindings = container.PortBindings;
        var environment = container.Environment;
        var labels = new Dictionary<string, string>();
        var identifier = container.GetLabel(Constants.IdentifierLabel);
        if (identifier is not null)
            labels.Add(Constants.IdentifierLabel, identifier);
        var baseTag = container.GetLabel(Constants.BaseTagLabel);
        if (baseTag is not null)
            labels.Add(Constants.BaseTagLabel, baseTag);
        var createContainerResponse = await _dockerClient.Containers.CreateContainerAsync(
            new CreateContainerParameters
            {
                Name = container.ContainerName,
                Image = ImageNameHelper.BuildImageName(
                    container.ImageIdentifier,
                    container.ImageTag
                ),
                HostConfig = new HostConfig { PortBindings = portBindings },
                Env = environment,
                ExposedPorts = portBindings.Keys.ToDictionary(port => port, _ => new EmptyStruct()),
                Labels = labels,
            },
            cancellationToken
        );
        return createContainerResponse.ID;
    }

    private static List<PortBinding> CreateHostPortList(string hostPort)
    {
        return new List<PortBinding> { new() { HostPort = hostPort } };
    }
}
