using System.Text.Json;
using System.Text.RegularExpressions;

namespace ObsWebSocket.Codegen.Tasks.Generation;

/// <summary>
/// Every string vocabulary the protocol defines, and which <c>String</c> fields carry each one, derived from
/// <c>protocol.json</c> alone.
/// </summary>
/// <remarks>
/// <para>
/// The protocol states a vocabulary two ways. It declares a few as enums (<c>ObsOutputState</c>,
/// <c>ObsMediaInputAction</c>); a field carries one when its description cites the enum (<c>See
/// `ObsMediaInputAction` enum</c>) or its name is the enum's name without the <c>Obs</c> prefix
/// (<c>outputState</c>). The others it lists in the description of the request or event that reads the value
/// (<c>GetSceneItemBlendMethod</c>: <c>`OBS_BLEND_METHOD_DEFAULT`</c>, <c>`OBS_BLEND_METHOD_SRGB_OFF`</c>); the
/// field is the one <c>String</c> field there that is not a name or UUID, and the enum takes the field's name
/// without the category's prefix (<c>sceneItemBlendMethod</c> in "scene items" is <c>BlendMethod</c>).
/// </para>
/// <para>
/// A field name carries the same vocabulary wherever it appears, so <c>SetSceneItemBlendMethod</c> and the
/// events reporting a change are typed by the request that lists the values.
/// </para>
/// </remarks>
internal sealed partial class ProtocolEnums
{
    private readonly Dictionary<string, string> _fieldToEnum = [with(StringComparer.Ordinal)];
    private readonly List<EnumDefinition> _described = [];
    private readonly List<string> _unlinkedDeclared = [];
    private readonly List<(string Field, string First, string Second)> _conflicts = [];
    private readonly List<string> _unplacedVocabularies = [];

    /// <summary>Initializes a new instance of the <see cref="ProtocolEnums"/> class.</summary>
    public ProtocolEnums(ProtocolDefinition protocol)
    {
        ArgumentNullException.ThrowIfNull(protocol);
        LinkDeclared(protocol);
        CollectDescribed(protocol);
    }

    /// <summary>
    /// Gets the vocabularies listed in descriptions, as enum definitions whose values are the wire strings.
    /// </summary>
    public IReadOnlyList<EnumDefinition> Described => _described;

    /// <summary>Gets the string enums that are declared but that no field carries; every field of theirs would stay a string.</summary>
    public IReadOnlyList<string> UnlinkedDeclared => _unlinkedDeclared;

    /// <summary>Gets the field names two vocabularies claim.</summary>
    public IReadOnlyList<(string Field, string First, string Second)> Conflicts => _conflicts;

    /// <summary>Gets the requests and events listing a vocabulary with no field to carry it.</summary>
    public IReadOnlyList<string> UnplacedVocabularies => _unplacedVocabularies;

    /// <summary>The generated enum a <c>String</c> field carries, or <see langword="null"/> for a plain string.</summary>
    /// <param name="fieldName">The protocol field name, matched case sensitively.</param>
    public string? EnumFor(string fieldName) =>
        _fieldToEnum.TryGetValue(fieldName, out string? enumName) ? enumName : null;

    private void LinkDeclared(ProtocolDefinition protocol)
    {
        List<(string Owner, FieldDefinition Field)> fields = AllStringFields(protocol);
        foreach (EnumDefinition definition in protocol.Enums ?? [])
        {
            bool stringValued =
                definition.EnumIdentifiers.Count > 0
                && definition.EnumIdentifiers.TrueForAll(i =>
                    i.EnumValue.ValueKind == JsonValueKind.String
                );
            if (!stringValued)
            {
                continue;
            }

            string generatedName = StripObsPrefix(definition.EnumType);
            bool linked = false;
            foreach ((_, FieldDefinition field) in fields)
            {
                bool cited = field.ValueDescription.Contains(
                    $"`{definition.EnumType}`",
                    StringComparison.Ordinal
                );
                bool named = string.Equals(
                    Pascal(field.ValueName),
                    generatedName,
                    StringComparison.Ordinal
                );
                if (cited || named)
                {
                    Link(field.ValueName, generatedName);
                    linked = true;
                }
            }

            if (!linked)
            {
                _unlinkedDeclared.Add(definition.EnumType);
            }
        }
    }

    private void CollectDescribed(ProtocolDefinition protocol)
    {
        IEnumerable<(
            string Owner,
            string Category,
            string Description,
            IEnumerable<FieldDefinition> Fields
        )> owners =
        [
            .. protocol.Requests.Select(r =>
                (
                    r.RequestType,
                    r.Category,
                    r.Description,
                    (r.RequestFields ?? []).Concat(r.ResponseFields ?? [])
                )
            ),
            .. protocol.Events.Select(e =>
                (
                    e.EventType,
                    e.Category,
                    e.Description,
                    (IEnumerable<FieldDefinition>)(e.DataFields ?? [])
                )
            ),
        ];

        Dictionary<string, EnumDefinition> byName = [with(StringComparer.Ordinal)];
        foreach (
            (
                string owner,
                string category,
                string description,
                IEnumerable<FieldDefinition> ownerFields
            ) in owners
        )
        {
            string[] values =
            [
                .. WireIdentifier()
                    .Matches(description ?? string.Empty)
                    .Select(m => m.Groups[1].Value)
                    .Distinct(StringComparer.Ordinal),
            ];
            if (values.Length < 2)
            {
                continue;
            }

            FieldDefinition[] candidates =
            [
                .. ownerFields.Where(f =>
                    f.ValueType == "String"
                    && !f.ValueName.EndsWith("Name", StringComparison.Ordinal)
                    && !f.ValueName.EndsWith("Uuid", StringComparison.Ordinal)
                ),
            ];
            FieldDefinition? field =
                candidates.Length == 1 ? candidates[0] : ByLastWord(candidates, values);
            if (field is null)
            {
                _unplacedVocabularies.Add(owner);
                continue;
            }

            string enumName = Pascal(WithoutCategory(field.ValueName, category));
            if (!byName.ContainsKey(enumName))
            {
                EnumDefinition definition = new(
                    enumName,
                    [
                        .. values.Select(value => new EnumIdentifier(
                            value,
                            $"Maps to {value}.",
                            1,
                            Deprecated: false,
                            "",
                            JsonSerializer.SerializeToElement(value)
                        )),
                    ]
                );
                byName[enumName] = definition;
                _described.Add(definition);
            }

            Link(field.ValueName, enumName);
        }
    }

    private void Link(string fieldName, string enumName)
    {
        if (_fieldToEnum.TryGetValue(fieldName, out string? existing))
        {
            if (!string.Equals(existing, enumName, StringComparison.Ordinal))
            {
                _conflicts.Add((fieldName, existing, enumName));
            }

            return;
        }

        _fieldToEnum[fieldName] = enumName;
    }

    // With several free-text fields, the one named like the vocabulary: videoMixType for OBS_..._MIX_TYPE_*.
    private static FieldDefinition? ByLastWord(FieldDefinition[] candidates, string[] values)
    {
        string prefix = CommonPrefix(values).TrimEnd('_');
        string lastWord = prefix[(prefix.LastIndexOf('_') + 1)..];
        FieldDefinition[] matching =
        [
            .. candidates.Where(f =>
                f.ValueName.EndsWith(lastWord, StringComparison.OrdinalIgnoreCase)
            ),
        ];
        return matching.Length == 1 ? matching[0] : null;
    }

    private static string CommonPrefix(string[] values)
    {
        string prefix = values[0];
        foreach (string value in values)
        {
            int length = 0;
            while (
                length < prefix.Length && length < value.Length && prefix[length] == value[length]
            )
            {
                length++;
            }

            prefix = prefix[..length];
        }

        return prefix;
    }

    // "scene items" names its fields sceneItem*, "inputs" input*.
    private static string WithoutCategory(string fieldName, string category)
    {
        string[] words = (category ?? string.Empty).Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries
        );
        if (words.Length == 0)
        {
            return fieldName;
        }

        words[^1] = words[^1].EndsWith('s') ? words[^1][..^1] : words[^1];
        string prefix = words[0] + string.Concat(words.Skip(1).Select(Pascal));
        return
            fieldName.Length > prefix.Length
            && fieldName.StartsWith(prefix, StringComparison.Ordinal)
            && char.IsUpper(fieldName[prefix.Length])
            ? fieldName[prefix.Length..]
            : fieldName;
    }

    private static List<(string Owner, FieldDefinition Field)> AllStringFields(
        ProtocolDefinition protocol
    ) =>
        [
            .. protocol.Requests.SelectMany(r =>
                (r.RequestFields ?? [])
                    .Concat(r.ResponseFields ?? [])
                    .Select(f => (r.RequestType, f))
            ),
            .. protocol.Events.SelectMany(e => (e.DataFields ?? []).Select(f => (e.EventType, f))),
        ];

    private static string StripObsPrefix(string name) =>
        name.StartsWith("Obs", StringComparison.Ordinal) && name.Length > 3 ? name[3..] : name;

    private static string Pascal(string name) =>
        name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];

    [GeneratedRegex("`(OBS_[A-Z0-9_]+)`")]
    private static partial Regex WireIdentifier();
}
