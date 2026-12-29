using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace ObsWebSocket.Analyzers;

internal static class OperationExtensions
{
    /// <summary>Tells whether a namespace has this full name.</summary>
    /// <param name="symbol">The namespace.</param>
    /// <param name="name">The name.</param>
    /// <returns>Whether it has.</returns>
    public static bool IsNamed(this INamespaceSymbol? symbol, string name) =>
        symbol?.ToDisplayString() == name;

    /// <summary>Gets what is converted, through any number of conversions.</summary>
    /// <param name="operation">The value.</param>
    /// <returns>What it was made from.</returns>
    public static IOperation WithoutConversions(this IOperation operation)
    {
        while (operation is IConversionOperation conversion)
        {
            operation = conversion.Operand;
        }

        return operation;
    }
}
