using System.Text.Json;
using System.Text.Json.Serialization;
using Garmin.Core;
using Spectre.Console.Cli;

namespace Garmin.Cli.Output;

/// <summary>
/// The CLI output contract (decision D013). In <c>--json</c> mode stdout carries exactly one
/// JSON object per invocation — <c>{ "data": ... }</c> on success,
/// <c>{ "error": { "code", "message" } }</c> on failure — with no ANSI and no prompts. Human
/// mode renders plain-text lines/fields. Exceptions are mapped to the documented exit codes:
/// 0 success, 1 transport/local/unexpected, 2 invalid arguments, 3 authentication/permission;
/// the stable error codes and their mapping are documented on <see cref="CliErrorCodes"/>.
/// </summary>
/// <remarks>
/// All writes go to the injected <see cref="TextWriter"/> (stdout in production) so tests can
/// capture the contract without a real console.
/// </remarks>
internal sealed class CommandOutput
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    private readonly TextWriter _writer;

    /// <summary>Creates a new instance.</summary>
    /// <param name="isJson">True when the global <c>--json</c> flag was present.</param>
    /// <param name="writer">The stdout replacement; production passes <see cref="Console.Out"/>.</param>
    public CommandOutput(bool isJson, TextWriter writer)
    {
        IsJson = isJson;
        ArgumentNullException.ThrowIfNull(writer);
        _writer = writer;
    }

    /// <summary>True when the JSON machine contract is active.</summary>
    public bool IsJson { get; }

    /// <summary>
    /// Writes the success payload as one <c>{ "data": ... }</c> object. Only valid in JSON mode;
    /// human-mode commands render their result through the line/field writers instead.
    /// </summary>
    public void WriteSuccess(object data)
    {
        ArgumentNullException.ThrowIfNull(data);
        EnsureJsonMode(nameof(WriteSuccess));

        _writer.WriteLine(JsonSerializer.Serialize(new { data }, JsonOptions));
    }

    /// <summary>
    /// Writes the no-data success token <c>{ "data":null }</c> (decision D031): a successful
    /// no-data response (HTTP 204 per D028) carries an explicit null payload. Only valid in
    /// JSON mode; human-mode commands render their own no-data line.
    /// </summary>
    public void WriteNoData()
    {
        EnsureJsonMode(nameof(WriteNoData));
        _writer.WriteLine("{\"data\":null}");
    }

    /// <summary>Writes one plain line in human mode; throws in JSON mode to protect the contract.</summary>
    public void WriteLine(string text)
    {
        EnsureHumanMode(nameof(WriteLine));
        _writer.WriteLine(text);
    }

    /// <summary>Writes one <c>label: value</c> field in human mode; throws in JSON mode.</summary>
    public void WriteField(string label, string value)
    {
        EnsureHumanMode(nameof(WriteField));
        _writer.WriteLine($"{label}: {value}");
    }

    /// <summary>
    /// Writes one <c>warning[code]: message</c> line in human mode. JSON-mode warnings travel
    /// inside the result's <c>warnings</c> array, so this throws in JSON mode.
    /// </summary>
    public void WriteWarning(CliWarning warning)
    {
        ArgumentNullException.ThrowIfNull(warning);
        EnsureHumanMode(nameof(WriteWarning));
        _writer.WriteLine($"warning[{warning.Code}]: {warning.Message}");
    }

    /// <summary>
    /// Maps <paramref name="exception"/> to the documented exit code and error code, renders the
    /// failure per the active contract, and returns the process exit code.
    /// </summary>
    public int WriteFailure(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        (int exitCode, string code, string message) = Classify(error);

        if (IsJson)
        {
            _writer.WriteLine(JsonSerializer.Serialize(new { error = new { code, message } }, JsonOptions));
        }
        else
        {
            _writer.WriteLine($"error[{code}]: {message}");
        }

        return exitCode;
    }

    private static (int ExitCode, string Code, string Message) Classify(Exception error)
    {
        return error switch
        {
            OperationCanceledException => (1, CliErrorCodes.Cancelled, "The operation was cancelled."),
            Auth.LoginRequiredException => (3, CliErrorCodes.AuthRequired, error.Message),
            InvalidArgumentsException invalid => (
                2,
                invalid.ErrorCode ?? CliErrorCodes.InvalidArgument,
                invalid.Message
            ),
            Auth.InvalidEncryptionKeyException => (2, CliErrorCodes.InvalidEncryptionKey, error.Message),
            GarminApiException api when api.StatusCode is 401 or 403 => (3, CliErrorCodes.AuthFailed, api.Message),
            GarminApiException api => (1, CliErrorCodes.ApiError, api.Message),
            HttpRequestException => (1, CliErrorCodes.TransportError, error.Message),
            CommandRuntimeException => (2, CliErrorCodes.InvalidArgument, error.Message),
            _ => (1, CliErrorCodes.LocalError, error.Message),
        };
    }

    private void EnsureJsonMode(string methodName)
    {
        if (!IsJson)
        {
            throw new InvalidOperationException(
                $"{methodName} is only valid in --json mode; human-mode commands render lines and fields."
            );
        }
    }

    private void EnsureHumanMode(string methodName)
    {
        if (IsJson)
        {
            throw new InvalidOperationException(
                $"{methodName} is human-mode rendering and must not run in --json mode (stdout carries only the JSON contract)."
            );
        }
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
