using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using ObsWebSocket.Core;

namespace ObsWebSocket.DependencyInjection;

/// <summary>Registers a client whose address is a connection string of the host.</summary>
public static class ObsWebSocketHostApplicationBuilderExtensions
{
    /// <summary>Adds one <see cref="ObsWebSocketClient"/>, with its address from a connection string.</summary>
    /// <param name="builder">The host.</param>
    /// <param name="connectionName">
    /// The name of the connection string, such as <c>ws://localhost:4455</c>. It may carry the password, as
    /// <c>ws://localhost:4455?password=secret</c>.
    /// </param>
    /// <param name="configure">Sets the other options.</param>
    /// <returns>A builder for this client.</returns>
    /// <exception cref="InvalidOperationException">There is no such connection string.</exception>
    public static IObsWebSocketClientBuilder AddObsWebSocketClient(
        this IHostApplicationBuilder builder,
        string connectionName,
        Action<ObsWebSocketClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(connectionName);
        string connectionString = builder.Configuration.GetConnectionString(connectionName)
            ?? throw new InvalidOperationException(
                $"There is no connection string '{connectionName}'. Add ConnectionStrings:{connectionName}, for example ws://localhost:4455."
            );
        return builder.Services.AddObsWebSocketClient(options =>
        {
            Apply(new Uri(connectionString, UriKind.Absolute), options);
            configure?.Invoke(options);
        });
    }

    /// <summary>Takes the address and the password apart, so that no log of the address shows the password.</summary>
    private static void Apply(Uri connection, ObsWebSocketClientOptions options)
    {
        const string PasswordField = "password=";
        string? password = connection
            .Query.TrimStart('?')
            .Split('&')
            .FirstOrDefault(static field =>
                field.StartsWith(PasswordField, StringComparison.OrdinalIgnoreCase)
            );
        if (password is not null)
        {
            options.Password = Uri.UnescapeDataString(password[PasswordField.Length..]);
        }

        options.ServerUri = new UriBuilder(connection) { Query = string.Empty }.Uri;
    }
}
