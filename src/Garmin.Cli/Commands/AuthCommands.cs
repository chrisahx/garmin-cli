using Garmin.Cli.Auth;
using Garmin.Cli.Output;
using Spectre.Console.Cli;

namespace Garmin.Cli.Commands;

/// <summary>
/// <c>garmin auth login</c> — exchanges a Garmin personal API key for a bearer token and stores
/// the encrypted credentials (D003/D011). The key comes from <c>GARMIN_PERSONAL_API_KEY</c> or,
/// when interactive and not under <c>--json</c>, a hidden prompt.
/// </summary>
internal sealed class AuthLoginCommand(LocalAuth auth, CommandOutput output) : AsyncCommand<EmptyCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        EmptyCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        AuthLoginResult result = await auth.LoginAsync(cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(result);
        }
        else
        {
            output.WriteLine("logged in");
            output.WriteField("key provider", result.KeyProvider.ToString().ToLowerInvariant());
            output.WriteField("token expires", result.TokenExpiresAt.ToString("O"));
            foreach (CliWarning warning in result.Warnings)
            {
                output.WriteWarning(warning);
            }
        }

        return 0;
    }
}

/// <summary>
/// <c>garmin auth status</c> — reports the authentication state (environment / signed_out /
/// local), the recorded key provider and the cached-token expiry. Never calls the API (AC3).
/// </summary>
internal sealed class AuthStatusCommand(LocalAuth auth, CommandOutput output) : AsyncCommand<EmptyCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        EmptyCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        AuthStatusResult result = await auth.StatusAsync(cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(result);
        }
        else
        {
            output.WriteLine($"state: {result.State}");
            if (result.KeyProvider is { } provider)
            {
                output.WriteField("key provider", provider.ToString().ToLowerInvariant());
            }

            if (result.CachedTokenExpiresAt is { } expiresAt)
            {
                output.WriteField("cached token expires", expiresAt.ToString("O"));
            }

            foreach (CliWarning warning in result.Warnings)
            {
                output.WriteWarning(warning);
            }
        }

        return 0;
    }
}

/// <summary>
/// <c>garmin auth logout</c> — deletes the stored credentials and the CLI-managed encryption key
/// (Native/File; External keys are never deleted). A failed key deletion stays retryable via the
/// KeyCleanup protocol (D009): running logout again retries the recorded deletion and, once it
/// succeeds, clears the cleanup row and unblocks login.
/// </summary>
internal sealed class AuthLogoutCommand(LocalAuth auth, CommandOutput output) : AsyncCommand<EmptyCommandSettings>
{
    public override async Task<int> ExecuteAsync(
        CommandContext context,
        EmptyCommandSettings settings,
        CancellationToken cancellationToken
    )
    {
        AuthLogoutResult result = await auth.LogoutAsync(cancellationToken);

        if (output.IsJson)
        {
            output.WriteSuccess(result);
        }
        else
        {
            output.WriteLine(
                result switch
                {
                    { WasSignedIn: true } => "logged out",
                    { KeyCleanupCompleted: true } => "key cleanup completed",
                    _ => "already signed out",
                }
            );
            foreach (CliWarning warning in result.Warnings)
            {
                output.WriteWarning(warning);
            }
        }

        return 0;
    }
}
