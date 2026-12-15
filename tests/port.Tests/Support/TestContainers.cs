using Docker.DotNet.Models;

namespace port.Tests.Support;

internal static class TestContainers
{
    public static Container Create(
        string id,
        string name,
        string image,
        string imageId = "sha256:image",
        bool running = true,
        Dictionary<string, string>? labels = null,
        string[]? hostPorts = null,
        string[]? environment = null
    ) =>
        new(
            new ContainerListResponse
            {
                ID = id,
                ImageID = imageId,
                Image = image,
                Names = [$"/{name}"],
                Labels = labels ?? [],
            },
            new ContainerInspectResponse
            {
                Created = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                HostConfig = new HostConfig
                {
                    PortBindings = (hostPorts ?? []).ToDictionary(
                        hostPort => $"{hostPort}/tcp",
                        hostPort => (IList<PortBinding>)[new PortBinding { HostPort = hostPort }]
                    ),
                },
                Config = new Docker.DotNet.Models.Config { Env = environment ?? [] },
                State = new ContainerState { Running = running },
            }
        );

    public static Container CreatedByPort(
        string id,
        string identifier,
        string imageName,
        string tag,
        string imageId = "sha256:image",
        string[]? hostPorts = null
    ) =>
        Create(
            id,
            $"{identifier}.{tag}",
            $"{imageName}:{tag}",
            imageId,
            labels: new Dictionary<string, string>
            {
                [Constants.IdentifierLabel] = identifier,
                [Constants.BaseTagLabel] = tag,
            },
            hostPorts: hostPorts
        );
}
