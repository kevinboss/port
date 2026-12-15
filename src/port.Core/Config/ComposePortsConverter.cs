using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.Serialization;

namespace port.Config;

/// <summary>
/// Reads docker-compose ports in short syntax ("8080:80") and long syntax
/// (a mapping with target, published and protocol) as short-syntax strings.
/// </summary>
public class ComposePortsConverter : IYamlTypeConverter
{
    // Applied only through [YamlConverter] on ComposeService: ports and environment
    // share the type List<string>, so matching by type would mix them up.
    public bool Accepts(Type type) => false;

    public object? ReadYaml(IParser parser, Type type, ObjectDeserializer rootDeserializer)
    {
        if (!parser.TryConsume<SequenceStart>(out _))
        {
            parser.SkipThisAndNestedEvents();
            return null;
        }

        var result = new List<string>();
        while (!parser.TryConsume<SequenceEnd>(out _))
        {
            result.Add(
                parser.TryConsume<Scalar>(out var scalar) ? scalar.Value : ReadLongSyntax(parser)
            );
        }

        return result;
    }

    private static string ReadLongSyntax(IParser parser)
    {
        var start = parser.Consume<MappingStart>();
        var fields = new Dictionary<string, string>();
        while (!parser.TryConsume<MappingEnd>(out _))
        {
            var key = parser.Consume<Scalar>().Value;
            if (parser.TryConsume<Scalar>(out var value))
                fields[key] = value.Value;
            else
                parser.SkipThisAndNestedEvents();
        }

        if (!fields.TryGetValue("target", out var target))
            throw new YamlException(start.Start, start.End, "Port mapping has no 'target'");

        var port = fields.TryGetValue("published", out var published)
            ? $"{published}:{target}"
            : target;
        return fields.TryGetValue("protocol", out var protocol) ? $"{port}/{protocol}" : port;
    }

    public void WriteYaml(IEmitter emitter, object? value, Type type, ObjectSerializer serializer)
    {
        throw new NotSupportedException("Writing is not supported");
    }
}
