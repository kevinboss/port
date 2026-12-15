using System.Runtime.InteropServices;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace port.Config;

public static class ConfigFactory
{
    private const string ConfigFileName = ".port";
    private const string OldConfigFileName = ".dcma";

    public static Config GetOrCreateConfig() =>
        GetOrCreateConfig(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Directory.GetCurrentDirectory()
        );

    internal static Config GetOrCreateConfig(string userProfilePath, string workingDirectory)
    {
        var configFilePath = Path.Combine(userProfilePath, ConfigFileName);

        RenameIfNecessary(Path.Combine(userProfilePath, OldConfigFileName), configFilePath);

        Config? globalConfig = null;
        if (File.Exists(configFilePath))
        {
            MigrateIfNecessary(configFilePath);
            globalConfig = LoadConfig(configFilePath);
        }

        if (globalConfig == null)
        {
            globalConfig = CreateDefault();
            PersistConfig(globalConfig, configFilePath);
        }

        var composeFile = ComposeFileParser.TryParseFromDirectory(workingDirectory);
        return composeFile == null
            ? globalConfig
            : ConfigMerger.MergeWithComposeFile(globalConfig, composeFile);
    }

    private static void RenameIfNecessary(string oldConfigFilePath, string configFilePath)
    {
        if (File.Exists(oldConfigFilePath) && !File.Exists(configFilePath))
        {
            File.Move(oldConfigFilePath, configFilePath);
        }
    }

    public static string GetConfigFilePath()
    {
        var userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var configFilePath = Path.Combine(userProfilePath, ConfigFileName);
        return configFilePath;
    }

    private static void MigrateIfNecessary(string path)
    {
        var yaml = File.ReadAllText(path);
        var versionDeserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();
        var version = Deserialize<ConfigVersion?>(versionDeserializer, yaml, path);
        var serializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        switch (version?.Version)
        {
            case Versions.V10:
                PersistConfig(
                    ConfigMigrations.Migrate10To11(Deserialize<Config10>(serializer, yaml, path)),
                    path
                );
                break;
            case Versions.V11:
                break;
        }
    }

    private static Config? LoadConfig(string path)
    {
        var yaml = File.ReadAllText(path);
        var serializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        var config = Deserialize<Config?>(serializer, yaml, path);
        var duplicate = config
            ?.ImageConfigs.GroupBy(c => c.Identifier, StringComparer.Ordinal)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate != null)
        {
            throw new InvalidOperationException(
                $"Config file {path} defines the identifier '{duplicate.Key}' more than once"
            );
        }

        return config;
    }

    private static T Deserialize<T>(IDeserializer deserializer, string yaml, string path)
    {
        try
        {
            return deserializer.Deserialize<T>(yaml);
        }
        catch (YamlException e)
        {
            throw new InvalidOperationException(
                $"Config file {path} is invalid (line {e.Start.Line}, column {e.Start.Column}): {e.Message}",
                e
            );
        }
    }

    private static Config CreateDefault() =>
        new Config
        {
            DockerEndpoint = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
                ? "npipe://./pipe/docker_engine"
                : "unix:///var/run/docker.sock",
            ImageConfigs = new List<Config.ImageConfig>
            {
                new()
                {
                    Identifier = "Getting.Started",
                    ImageName = "docker/getting-started",
                    ImageTags = new List<string> { "latest" },
                    Ports = new List<string> { "80:80" },
                },
            },
        };

    private static void PersistConfig(Config config, string path)
    {
        var serializer = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .Build();
        var yaml = serializer.Serialize(config);
        File.WriteAllText(path, yaml);
    }

    public class ConfigVersion
    {
        public string Version { get; set; } = null!;
    }
}
