using System.Text.Json;
using System.Text.RegularExpressions;
using ObsWebSocket.Codegen.Tasks.Protocol;

namespace ObsWebSocket.Codegen.Tasks.Model;

/// <summary>Finds the texts the protocol gives a fixed set of values, and the fields that take each set.</summary>
/// <remarks>
/// <para>
/// The protocol declares some sets as enums, such as <c>ObsOutputState</c>. A field takes one when its description names
/// the enum (<c>See `ObsMediaInputAction` enum</c>) or when it is named like it (<c>outputState</c>). It lists the others
/// in the description of the request that reads the value, such as <c>GetSceneItemBlendMethod</c>. There the field is the
/// one text that is no name or UUID, and the enum gets the name of the field without the category:
/// <c>sceneItemBlendMethod</c> in "scene items" is <c>BlendMethod</c>.
/// </para>
/// <para>
/// A field takes the same set wherever it occurs, so <c>SetSceneItemBlendMethod</c> and the events are typed by the
/// request that lists the values.
/// </para>
/// </remarks>
internal sealed partial class Vocabularies
{
    private readonly Findings _findings;
    private readonly Dictionary<string, TextEnum> _byField = [with(StringComparer.Ordinal)];
    private readonly Dictionary<string, TextEnum> _byName = [with(StringComparer.Ordinal)];

    /// <summary>Initializes a new instance of the <see cref="Vocabularies"/> class.</summary>
    /// <param name="protocol">The protocol.</param>
    /// <param name="findings">Takes the sets that fit no field.</param>
    public Vocabularies(ProtocolDefinition protocol, Findings findings)
    {
        _findings = findings;
        FieldDefinition[] texts =
        [
            .. protocol
                .Requests.SelectMany(request =>
                    request.RequestFields.Concat(request.ResponseFields)
                )
                .Concat(protocol.Events.SelectMany(definition => definition.DataFields))
                .Where(field => field.ValueType is "String"),
        ];
        foreach (EnumDefinition definition in protocol.Enums.Where(IsText))
        {
            AddDeclared(definition, texts);
        }

        foreach (RequestDefinition request in protocol.Requests)
        {
            AddDescribed(
                request.RequestType,
                request.Category,
                request.Description,
                request.RequestFields.Concat(request.ResponseFields)
            );
        }

        foreach (EventDefinition definition in protocol.Events)
        {
            AddDescribed(
                definition.EventType,
                definition.Category,
                definition.Description,
                definition.DataFields
            );
        }

        // The hand-written objects that have these fields name the enums themselves.
        foreach (
            (string name, IReadOnlyList<string> values) in ProtocolAmendments.NestedVocabularies
        )
        {
            _ = _byName.TryAdd(
                name,
                Create(name, [.. values.Select(value => (value, (string?)null))])
            );
        }
    }

    /// <summary>Gets the enums.</summary>
    public IReadOnlyCollection<TextEnum> Enums => _byName.Values;

    [GeneratedRegex(
        "`(OBS_[A-Z0-9_]+)`",
        RegexOptions.ExplicitCapture | RegexOptions.NonBacktracking
    )]
    private static partial Regex ListedValue { get; }

    /// <summary>Tells whether the values of an enum are texts.</summary>
    /// <param name="definition">The enum.</param>
    /// <returns>Whether they are.</returns>
    public static bool IsText(EnumDefinition definition) =>
        definition.EnumIdentifiers.All(member =>
            member.EnumValue.ValueKind is JsonValueKind.String
            && member.ValueText == member.EnumIdentifier
        );

    /// <summary>Finds the enum a text field takes.</summary>
    /// <param name="fieldName">The name of the field.</param>
    /// <returns>The enum, or <see langword="null"/> when the field takes any text.</returns>
    public TextEnum? Of(string fieldName) => _byField.GetValueOrDefault(fieldName);

    private static TextEnum Create(
        string name,
        IReadOnlyList<(string Text, string? Description)> values
    )
    {
        int prefix = CommonPrefix([.. values.Select(value => value.Text)]).Length;
        return new(
            name,
            [
                .. values.Select(value => new TextEnumMember(
                    Names.PascalWords(value.Text[prefix..]),
                    value.Text,
                    value.Description
                )),
            ]
        );
    }

    /// <summary>Finds the words all values start with, such as <c>OBS_MEDIA_STATE_</c>.</summary>
    private static string CommonPrefix(string[] values)
    {
        ReadOnlySpan<char> prefix = values[0];
        foreach (string value in values)
        {
            prefix = prefix[..prefix.CommonPrefixLength(value)];
        }

        return prefix[..(prefix.LastIndexOf('_') + 1)].ToString();
    }

    /// <summary>Drops the category a name starts with: "scene items" names its fields <c>sceneItem…</c>.</summary>
    private static string WithoutCategory(string fieldName, string category)
    {
        string prefix = Names.Camel(Names.PascalWords(category)).TrimEnd('s');
        return
            fieldName.StartsWith(prefix, StringComparison.Ordinal)
            && fieldName.Length > prefix.Length
            && char.IsUpper(fieldName[prefix.Length])
            ? fieldName[prefix.Length..]
            : fieldName;
    }

    /// <summary>Picks the field that takes the values: the only candidate, or the one named like them.</summary>
    private static FieldDefinition? Carrier(FieldDefinition[] candidates, string[] values)
    {
        string lastWord = CommonPrefix(values).Split('_', StringSplitOptions.RemoveEmptyEntries)[
            ^1
        ];
        if (candidates is [var only])
        {
            return only;
        }

        FieldDefinition[] named =
        [
            .. candidates.Where(field =>
                field.ValueName.EndsWith(lastWord, StringComparison.OrdinalIgnoreCase)
            ),
        ];
        return named is [var match] ? match : null;
    }

    private void AddDeclared(EnumDefinition definition, FieldDefinition[] texts)
    {
        TextEnum vocabulary = Create(
            definition.EnumType.StartsWith("Obs", StringComparison.Ordinal)
                ? definition.EnumType[3..]
                : definition.EnumType,
            [
                .. definition.EnumIdentifiers.Select(member =>
                    (member.ValueText, (string?)member.Description)
                ),
            ]
        );
        FieldDefinition[] fields =
        [
            .. texts.Where(field =>
                field.ValueDescription.Contains(
                    $"`{definition.EnumType}`",
                    StringComparison.Ordinal
                )
                || Names.Pascal(field.ValueName) == vocabulary.Name
            ),
        ];
        if (fields is [])
        {
            _findings.UnusedVocabulary(definition.EnumType);
        }

        foreach (FieldDefinition field in fields)
        {
            Link(field, vocabulary);
        }
    }

    private void AddDescribed(
        string owner,
        string category,
        string description,
        IEnumerable<FieldDefinition> fields
    )
    {
        string[] values =
        [
            .. ListedValue
                .Matches(description)
                .Select(match => match.Value.Trim('`'))
                .Distinct(StringComparer.Ordinal),
        ];
        if (values.Length < 2)
        {
            return;
        }

        FieldDefinition[] candidates =
        [
            .. fields.Where(field =>
                field.ValueType is "String"
                && !field.ValueName.EndsWith("Name", StringComparison.Ordinal)
                && !field.ValueName.EndsWith("Uuid", StringComparison.Ordinal)
            ),
        ];
        if (Carrier(candidates, values) is { } carrier)
        {
            Link(
                carrier,
                Create(
                    Names.Pascal(WithoutCategory(carrier.ValueName, category)),
                    [.. values.Select(value => (value, (string?)null))]
                )
            );
        }
        else
        {
            _findings.UnplacedVocabulary(owner);
        }
    }

    private void Link(FieldDefinition field, TextEnum vocabulary)
    {
        _ = _byName.TryAdd(vocabulary.Name, vocabulary);
        if (
            !_byField.TryAdd(field.ValueName, vocabulary)
            && _byField[field.ValueName].Name != vocabulary.Name
        )
        {
            _findings.ConflictingVocabularies(
                field.ValueName,
                _byField[field.ValueName].Name,
                vocabulary.Name
            );
        }
    }
}
