using Microsoft.CodeAnalysis;

namespace ObsWebSocket.Analyzers;

/// <summary>The rules. Their ids can be suppressed one by one.</summary>
public static class Rules
{
    /// <summary>The rule against arguments of a request without their names.</summary>
    public static readonly DiagnosticDescriptor NameArguments = new(
        "OBSWS001",
        "Name the arguments of a request",
        "Name the arguments of '{0}', whose order can change with the protocol",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        "The parameters follow the fields of the protocol. A field that OBS adds can move the others, and an argument without a name then sets another field.",
        Help
    );

    /// <summary>The rule against typed reads of a parallel batch.</summary>
    public static readonly DiagnosticDescriptor ParallelRead = new(
        "OBSWS002",
        "OBS mixes up the results of a parallel batch",
        "'{0}' gives no result of a parallel batch, because OBS mixes them up",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        "In a parallel batch OBS can give a result the name and id of another request. Run the batch serially to read its results.",
        Help
    );

    /// <summary>The rule against a sleep that does not fit its batch.</summary>
    public static readonly DiagnosticDescriptor Sleep = new(
        "OBSWS003",
        "OBS refuses this Sleep",
        "{0}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        "A batch of type SerialRealtime sleeps for sleepMillis and one of type SerialFrame for sleepFrames. OBS refuses anything else.",
        Help
    );

    private const string Category = "Usage";
    private const string Help = "https://github.com/Agash/ObsWebSocket#analyzers";
}
