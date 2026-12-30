using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using MessagePack;
using ObsWebSocket.Core.Protocol.Responses;
using ObsWebSocket.Core.Wire;
using SerializerFoundation;

namespace ObsWebSocket.Tests;

/// <summary>
/// A generated record can name a collection type that nothing in the MessagePack resolver chain
/// knows how to build. It costs nothing on JSON and makes the message completely unreadable on
/// MessagePack, which is how <c>GetCanvasList</c> and <c>GetInputAudioTracks</c> both shipped
/// broken on one transport only. This walks the generated surface so the next one fails here.
/// </summary>
[TestClass]
[SuppressMessage(
    "ApiDesign",
    "RS0030",
    Justification = "Every generated message is tested, a new one without adding it to a list. The tests are never trimmed."
)]
public sealed class FormatterCoverageTests
{
    private static readonly string[] _generatedNamespaces =
    [
        "ObsWebSocket.Core.Protocol.Requests",
        "ObsWebSocket.Core.Protocol.Responses",
        "ObsWebSocket.Core.Protocol.Events",
        "ObsWebSocket.Core.Protocol.Common",
    ];

    private static readonly MethodInfo _createFormatter = typeof(MessagePackFormatterFactory)
        .GetMethods()
        .Single(m =>
            m.Name == nameof(MessagePackFormatterFactory.CreateFormatter) && m.IsGenericMethod
        )
        .MakeGenericMethod(typeof(ArrayPoolListWriteBuffer), typeof(ReadOnlySpanReadBuffer));

    [TestMethod]
    public void GeneratedProperties_Every_HasMessagePackFormatter()
    {
        List<string> missing = [];

        foreach (Type generated in GeneratedTypes(_generatedNamespaces))
        {
            foreach (
                PropertyInfo property in generated.GetProperties(
                    BindingFlags.Public | BindingFlags.Instance
                )
            )
            {
                // MessagePack never reads an ignored member, so it needs no formatter.
                if (Attribute.IsDefined(property, typeof(IgnoreMemberAttribute)))
                {
                    continue;
                }

                Type type = Nullable.GetUnderlyingType(property.PropertyType)
                    ?? property.PropertyType;

                // Primitives, enums and the generated records themselves are covered by the built
                // in and source generated resolvers; the constructed generics are what get missed.
                if (!type.IsGenericType || !Serves(type))
                {
                    if (type.IsGenericType)
                    {
                        missing.Add($"{generated.Name}.{property.Name} -> {Describe(type)}");
                    }
                }
            }
        }

        Assert.IsEmpty(
            missing,
            $"No MessagePack formatter for: {string.Join(", ", missing.Distinct())}"
        );
    }

    /// <summary>Lists of them are covered above, for every list a protocol type has.</summary>
    [TestMethod]
    public void Stubs_Every_HasMessagePackFormatter()
    {
        List<string> missing = [];

        Type[] stubs = [.. GeneratedTypes(["ObsWebSocket.Core.Protocol.Common"])];
        Assert.IsGreaterThan(10, stubs.Length, "expected the stub types to be discovered");

        foreach (Type stub in stubs)
        {
            if (!Serves(stub))
            {
                missing.Add(stub.Name);
            }
        }

        Assert.IsEmpty(missing, $"No MessagePack formatter for: {string.Join(", ", missing)}");
    }

    /// <summary>
    /// Whether the serializer's formatter chain serves <paramref name="type"/> over the buffers
    /// <see cref="MessagePackSerializer"/> uses. The resolver itself cannot say: it hands back a
    /// formatter that throws on use for a type no factory serves.
    /// </summary>
    internal static bool Serves(Type type) =>
        _createFormatter.Invoke(MessagePackWireFormat.Formatters, [type]) is not null;

    private static IEnumerable<Type> GeneratedTypes(string[] namespaces) =>
        typeof(GetVersionResponseData)
            .Assembly.GetTypes()
            .Where(t =>
                t.IsClass
                && !t.IsAbstract
                && t.IsPublic
                && t.Namespace is not null
                && namespaces.Contains(t.Namespace, StringComparer.Ordinal)
            );

    private static string Describe(Type type) =>
        $"{type.Name}<{string.Join(", ", type.GetGenericArguments().Select(a => a.Name))}>";
}
