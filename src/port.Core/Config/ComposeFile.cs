using YamlDotNet.Serialization;

namespace port.Config;

public class ComposeFile
{
    public string? Version { get; set; }
    public Dictionary<string, ComposeService> Services { get; set; } = new();
}

public class ComposeService
{
    public string? Image { get; set; }

    [YamlConverter(typeof(ComposePortsConverter))]
    public List<string>? Ports { get; set; }

    [YamlConverter(typeof(EnvironmentVariableConverter))]
    public List<string>? Environment { get; set; }
}
