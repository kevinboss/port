using port.Config;
using port.Tests.Support;

namespace port.Tests.Config;

public sealed class ConfigFactoryTests : IDisposable
{
    private readonly TempDirectory _home = new();
    private readonly TempDirectory _workingDirectory = new();

    public void Dispose()
    {
        _home.Dispose();
        _workingDirectory.Dispose();
    }

    private port.Config.Config Load() =>
        ConfigFactory.GetOrCreateConfig(_home.Path, _workingDirectory.Path);

    [Fact]
    public void Writes_a_default_config_when_none_exists()
    {
        var config = Load();

        var image = Assert.Single(config.ImageConfigs);
        Assert.Equal("Getting.Started", image.Identifier);
        Assert.Equal(["latest"], image.ImageTags);
        Assert.Equal(Versions.V11, config.Version);
        Assert.False(string.IsNullOrEmpty(config.DockerEndpoint));
        Assert.True(_home.Exists(".port"));
    }

    [Fact]
    public void The_written_default_config_loads_again_unchanged()
    {
        var created = Load();
        var reloaded = Load();

        Assert.Equal(created.DockerEndpoint, reloaded.DockerEndpoint);
        var image = Assert.Single(reloaded.ImageConfigs);
        Assert.Equal("docker/getting-started", image.ImageName);
        Assert.Equal(["80:80"], image.Ports);
    }

    [Fact]
    public void Loads_an_existing_config()
    {
        _home.Write(
            ".port",
            """
            version: 1.1
            dockerEndpoint: unix:///var/run/docker.sock
            imageConfigs:
              - identifier: Nginx
                imageName: nginx
                imageTags:
                  - alpine
                  - alpine-slim
                ports:
                  - 8080:80
                environment:
                  - MODE=dev
            """
        );

        var config = Load();

        Assert.Equal("unix:///var/run/docker.sock", config.DockerEndpoint);
        var image = config.GetImageConfigByIdentifier("Nginx");
        Assert.Equal("nginx", image.ImageName);
        Assert.Equal(["alpine", "alpine-slim"], image.ImageTags);
        Assert.Equal(["8080:80"], image.Ports);
        Assert.Equal(["MODE=dev"], image.Environment);
    }

    [Fact]
    public void Ports_and_environment_default_to_empty_when_omitted()
    {
        _home.Write(
            ".port",
            """
            version: 1.1
            imageConfigs:
              - identifier: Alpine
                imageName: alpine
                imageTags: [latest]
            """
        );

        var image = Load().GetImageConfigByIdentifier("Alpine");

        Assert.Empty(image.Ports);
        Assert.Empty(image.Environment);
    }

    [Fact]
    public void Image_tags_default_to_empty_when_omitted()
    {
        _home.Write(
            ".port",
            """
            version: 1.1
            imageConfigs:
              - identifier: Alpine
                imageName: alpine
            """
        );

        Assert.Empty(Load().GetImageConfigByIdentifier("Alpine").ImageTags);
    }

    [Theory]
    [InlineData("# port config\nversion: 1.1\n")]
    [InlineData("\nversion: 1.1\n")]
    [InlineData("dockerEndpoint: unix:///var/run/docker.sock\nversion: 1.1\n")]
    public void Finds_the_version_anywhere_in_the_config(string header)
    {
        _home.Write(
            ".port",
            header + "imageConfigs:\n  - identifier: Alpine\n    imageName: alpine\n"
        );

        Assert.Equal("alpine", Load().GetImageConfigByIdentifier("Alpine").ImageName);
    }

    [Fact]
    public void Finds_a_version_1_0_below_other_keys_and_migrates_it()
    {
        _home.Write(
            ".port",
            """
            # old config
            dockerEndpoint: unix:///var/run/docker.sock
            version: 1.0
            images:
              - identifier: Nginx
                imageName: nginx
                imageTag: alpine
            """
        );

        Assert.Equal(["alpine"], Load().GetImageConfigByIdentifier("Nginx").ImageTags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n  \n")]
    [InlineData("# nothing yet\n")]
    public void An_empty_config_is_replaced_by_the_default(string content)
    {
        _home.Write(".port", content);

        Assert.Equal("Getting.Started", Assert.Single(Load().ImageConfigs).Identifier);
        Assert.Contains("Getting.Started", _home.Read(".port"), StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_an_identifier_defined_twice()
    {
        _home.Write(
            ".port",
            """
            version: 1.1
            imageConfigs:
              - identifier: Nginx
                imageName: nginx
                imageTags: [alpine]
              - identifier: Nginx
                imageName: nginx
                imageTags: [latest]
            """
        );

        var exception = Assert.Throws<InvalidOperationException>(Load);

        Assert.Contains("'Nginx'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Looking_up_an_unknown_identifier_names_it_in_the_error()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            Load().GetImageConfigByIdentifier("Missing")
        );

        Assert.Contains("'Missing'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Migrates_a_version_1_0_config_and_rewrites_the_file()
    {
        _home.Write(
            ".port",
            """
            version: 1.0
            dockerEndpoint: unix:///var/run/docker.sock
            images:
              - identifier: Nginx
                imageName: nginx
                imageTag: alpine
                ports:
                  - 8080:80
            """
        );

        var config = Load();

        Assert.Equal(Versions.V11, config.Version);
        Assert.Equal("unix:///var/run/docker.sock", config.DockerEndpoint);
        var image = Assert.Single(config.ImageConfigs);
        Assert.Equal(["alpine"], image.ImageTags);
        Assert.Equal(["8080:80"], image.Ports);
        Assert.Contains("imageTags:", _home.Read(".port"), StringComparison.Ordinal);
        Assert.DoesNotContain("imageTag:", _home.Read(".port"), StringComparison.Ordinal);
    }

    [Fact]
    public void Renames_an_old_dcma_config_to_port()
    {
        _home.Write(
            ".dcma",
            """
            version: 1.1
            imageConfigs:
              - identifier: Old
                imageName: old
                imageTags: [latest]
            """
        );

        var config = Load();

        Assert.Equal("Old", Assert.Single(config.ImageConfigs).Identifier);
        Assert.True(_home.Exists(".port"));
        Assert.False(_home.Exists(".dcma"));
    }

    [Fact]
    public void Keeps_an_existing_port_config_when_a_dcma_config_is_also_present()
    {
        _home.Write(".dcma", "version: 1.1\nimageConfigs: []\n");
        _home.Write(
            ".port",
            """
            version: 1.1
            imageConfigs:
              - identifier: Current
                imageName: current
                imageTags: [latest]
            """
        );

        var config = Load();

        Assert.Equal("Current", Assert.Single(config.ImageConfigs).Identifier);
        Assert.True(_home.Exists(".dcma"));
    }

    [Fact]
    public void Reports_the_file_and_position_of_invalid_yaml()
    {
        var path = _home.Write(
            ".port",
            """
            version: 1.1
            imageConfigs:
              - identifier: Nginx
                imageName: [nginx
            """
        );

        var exception = Assert.Throws<InvalidOperationException>(Load);

        Assert.Contains(path, exception.Message, StringComparison.Ordinal);
        Assert.Contains("line ", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_properties_the_config_does_not_know()
    {
        _home.Write(".port", "version: 1.1\nimageConfig: []\n");

        var exception = Assert.Throws<InvalidOperationException>(Load);

        Assert.Contains("imageConfig", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Compose_services_in_the_working_directory_override_and_extend_the_config()
    {
        _home.Write(
            ".port",
            """
            version: 1.1
            dockerEndpoint: unix:///var/run/docker.sock
            imageConfigs:
              - identifier: db
                imageName: postgres
                imageTags: ['15']
              - identifier: Nginx
                imageName: nginx
                imageTags: [alpine]
            """
        );
        _workingDirectory.Write(
            "compose.yaml",
            """
            services:
              db:
                image: postgres:17
              cache:
                image: redis:7
            """
        );

        var config = Load();

        Assert.Equal("unix:///var/run/docker.sock", config.DockerEndpoint);
        Assert.Equal(
            ["Nginx", "cache", "db"],
            config.ImageConfigs.Select(c => c.Identifier).Order(StringComparer.Ordinal)
        );
        Assert.Equal(["17"], config.GetImageConfigByIdentifier("db").ImageTags);
        Assert.DoesNotContain("redis", _home.Read(".port"), StringComparison.Ordinal);
    }

    [Fact]
    public void Merging_replaces_every_config_entry_a_compose_service_shares_an_identifier_with()
    {
        var config = new port.Config.Config
        {
            ImageConfigs =
            [
                new() { Identifier = "db", ImageName = "postgres" },
                new() { Identifier = "db", ImageName = "mysql" },
            ],
        };
        var composeFile = new ComposeFile
        {
            Services = { ["db"] = new ComposeService { Image = "postgres:17" } },
        };

        var merged = ConfigMerger.MergeWithComposeFile(config, composeFile);

        Assert.Equal(["17"], merged.GetImageConfigByIdentifier("db").ImageTags);
    }
}
