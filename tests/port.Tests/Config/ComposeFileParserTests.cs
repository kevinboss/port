using port.Config;
using port.Tests.Support;

namespace port.Tests.Config;

public sealed class ComposeFileParserTests : IDisposable
{
    private readonly TempDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    private port.Config.Config.ImageConfig ParseService(string yaml, string service)
    {
        var composeFile = ComposeFileParser.ParseComposeFile(_directory.Write("compose.yml", yaml));
        return ComposeFileParser.ConvertToImageConfig(service, composeFile.Services[service])!;
    }

    [Fact]
    public void Returns_null_when_the_directory_has_no_compose_file()
    {
        Assert.Null(ComposeFileParser.TryParseFromDirectory(_directory.Path));
    }

    [Fact]
    public void Prefers_docker_compose_yml_over_the_other_file_names()
    {
        _directory.Write("compose.yaml", "services: {}");
        _directory.Write("compose.yml", "services: {}");
        _directory.Write("docker-compose.yaml", "services: {}");
        var expected = _directory.Write("docker-compose.yml", "services: {}");

        Assert.Equal(expected, ComposeFileParser.FindComposeFile(_directory.Path));
    }

    [Fact]
    public void Falls_back_to_compose_yaml()
    {
        var expected = _directory.Write("compose.yaml", "services: {}");

        Assert.Equal(expected, ComposeFileParser.FindComposeFile(_directory.Path));
    }

    [Fact]
    public void Converts_a_service_and_ignores_keys_port_does_not_use()
    {
        var image = ParseService(
            """
            name: demo
            services:
              web:
                image: nginx:alpine
                restart: always
                depends_on: [db]
                ports:
                  - "8080:80"
                environment:
                  - MODE=dev
            volumes:
              data: {}
            """,
            "web"
        );

        Assert.Equal("web", image.Identifier);
        Assert.Equal("nginx", image.ImageName);
        Assert.Equal(["alpine"], image.ImageTags);
        Assert.Equal(["8080:80"], image.Ports);
        Assert.Equal(["MODE=dev"], image.Environment);
    }

    [Fact]
    public void Reads_environment_written_as_a_mapping()
    {
        var image = ParseService(
            """
            services:
              db:
                image: postgres:17
                environment:
                  POSTGRES_USER: app
                  POSTGRES_DB: appdb
            """,
            "db"
        );

        Assert.Equal(["POSTGRES_USER=app", "POSTGRES_DB=appdb"], image.Environment);
    }

    [Theory]
    [InlineData("nginx", "nginx", "latest")]
    [InlineData("nginx:1.27", "nginx", "1.27")]
    [InlineData("registry.local:5000/team/app", "registry.local:5000/team/app", "latest")]
    [InlineData("registry.local:5000/team/app:2.0", "registry.local:5000/team/app", "2.0")]
    [InlineData("nginx@sha256:0123abcd", "nginx", "sha256:0123abcd")]
    public void Splits_an_image_reference_into_name_and_tag(
        string reference,
        string expectedName,
        string expectedTag
    )
    {
        var image = ComposeFileParser.ConvertToImageConfig(
            "service",
            new ComposeService { Image = reference }
        );

        Assert.NotNull(image);
        Assert.Equal(expectedName, image.ImageName);
        Assert.Equal([expectedTag], image.ImageTags);
    }

    [Theory]
    [InlineData("80", "80:80")]
    [InlineData("8080:80", "8080:80")]
    [InlineData("127.0.0.1:8080:80", "8080:80")]
    public void Normalises_ports_to_host_and_container(string composePort, string expected)
    {
        var image = ComposeFileParser.ConvertToImageConfig(
            "service",
            new ComposeService { Image = "nginx", Ports = [composePort] }
        );

        Assert.NotNull(image);
        Assert.Equal([expected], image.Ports);
    }

    [Fact]
    public void A_service_without_ports_or_environment_gets_empty_lists()
    {
        var image = ParseService("services:\n  web:\n    image: nginx\n", "web");

        Assert.Empty(image.Ports);
        Assert.Empty(image.Environment);
    }

    [Fact]
    public void Services_without_an_image_are_left_out_of_the_merge()
    {
        var composeFile = ComposeFileParser.ParseComposeFile(
            _directory.Write(
                "compose.yml",
                """
                services:
                  built:
                    build: .
                  web:
                    image: nginx
                """
            )
        );

        var merged = ConfigMerger.MergeWithComposeFile(new port.Config.Config(), composeFile);

        Assert.Equal("web", Assert.Single(merged.ImageConfigs).Identifier);
    }
}
