using System.Text.Json;
using Garmin.Cli;
using Garmin.Cli.Auth;
using Garmin.Cli.Output;
using Garmin.Core;

namespace Garmin.Tests.Cli;

/// <summary>
/// Covers the D013 output contract: JSON success/failure envelopes, human rendering, and the
/// documented exception → exit-code/error-code table. Maps T008-TC05 (guidance), T008-TC10
/// (JSON contract) and T008-TC11 (human rendering) at the output layer; the command-level
/// cases live in <see cref="AuthCommandTests"/>.
/// </summary>
public sealed class CommandOutputTests
{
    // T008-TC10 (shape): JSON success is exactly one {"data": ...} object on stdout, no ANSI.
    [Fact]
    public void WriteSuccess_JsonMode_WritesSingleDataEnvelopeWithoutAnsi()
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: true, writer);

        output.WriteSuccess(new { state = "local", keyProvider = "native" });

        string text = writer.ToString();
        Assert.False(text.Contains('\u001b'), "output must not contain ANSI escape characters");
        using JsonDocument document = JsonDocument.Parse(text);
        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        Assert.True(document.RootElement.TryGetProperty("data", out JsonElement data));
        Assert.Equal("local", data.GetProperty("state").GetString());
        Assert.False(document.RootElement.TryGetProperty("error", out _));
        Assert.DoesNotContain("\n", text.TrimEnd()); // One line: a single JSON object.
    }

    // T008-TC10 (shape): JSON failure is exactly one {"error": {"code", "message"}} object.
    [Fact]
    public void WriteFailure_JsonMode_WritesErrorEnvelopeAndExitCode()
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: true, writer);

        int exitCode = output.WriteFailure(new LoginRequiredException());

        Assert.Equal(3, exitCode);
        string text = writer.ToString();
        Assert.False(text.Contains('\u001b'), "output must not contain ANSI escape characters");
        using JsonDocument document = JsonDocument.Parse(text);
        JsonElement error = document.RootElement.GetProperty("error");
        Assert.Equal("auth_required", error.GetProperty("code").GetString());
        Assert.Contains("garmin auth login", error.GetProperty("message").GetString());
        Assert.False(document.RootElement.TryGetProperty("data", out _));
    }

    // T008-TC05: the login-required guidance names both remedies.
    [Fact]
    public void LoginRequiredException_Message_NamesBothRemedies()
    {
        LoginRequiredException exception = new();

        Assert.Contains("garmin auth login", exception.Message);
        Assert.Contains("GARMIN_ACCESS_TOKEN", exception.Message);
    }

    // D013 exit-code table: every documented exception class maps to its exit code + stable code.
    public static TheoryData<Exception, int, string> FailureCases()
    {
        return new TheoryData<Exception, int, string>
        {
            { new LoginRequiredException(), 3, "auth_required" },
            { new InvalidArgumentsException("bad date"), 2, "invalid_argument" },
            { new InvalidArgumentsException("no key", "missing_api_key"), 2, "missing_api_key" },
            { new InvalidEncryptionKeyException("short key"), 2, "invalid_encryption_key" },
            { new GarminApiException("denied", 401), 3, "auth_failed" },
            { new GarminApiException("forbidden", 403), 3, "auth_failed" },
            { new GarminApiException("server error", 500), 1, "api_error" },
            { new HttpRequestException("connection reset"), 1, "transport_error" },
            { new InvalidOperationException("pending cleanup"), 1, "local_error" },
            // Spectre parse/runtime exceptions map to exit 2 too; their constructors are
            // internal, so that mapping is proven end-to-end in AuthCommandTests (real parse failure).
            { new OperationCanceledException(), 1, "cancelled" },
        };
    }

    [Theory]
    [MemberData(nameof(FailureCases))]
    public void WriteFailure_MapsExceptionToDocumentedExitCodeAndCode(
        Exception exception,
        int expectedExitCode,
        string expectedCode
    )
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: true, writer);

        int exitCode = output.WriteFailure(exception);

        Assert.Equal(expectedExitCode, exitCode);
        using JsonDocument document = JsonDocument.Parse(writer.ToString());
        Assert.Equal(expectedCode, document.RootElement.GetProperty("error").GetProperty("code").GetString());
    }

    // D013: the human mode never emits the JSON envelope.
    [Fact]
    public void WriteFailure_HumanMode_RendersPlainTextWithoutJsonEnvelope()
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: false, writer);

        int exitCode = output.WriteFailure(new LoginRequiredException());

        Assert.Equal(3, exitCode);
        string text = writer.ToString();
        Assert.DoesNotContain("\"error\"", text);
        Assert.DoesNotContain("{", text);
        Assert.Contains("garmin auth login", text);
    }

    // T008-TC11 support: human line/field/warning rendering stays plain text.
    [Fact]
    public void HumanWriters_RenderPlainLines()
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: false, writer);

        output.WriteLine("state: local");
        output.WriteField("key provider", "native");
        output.WriteWarning(new CliWarning("file_key_storage", "the key is file-protected"));

        string text = writer.ToString();
        Assert.Contains("state: local", text);
        Assert.Contains("key provider: native", text);
        Assert.Contains("warning[file_key_storage]: the key is file-protected", text);
        Assert.False(text.Contains('\u001b'), "output must not contain ANSI escape characters");
    }

    // D013: stdout carries only the JSON contract in --json mode; human writers must not be used.
    [Fact]
    public void HumanWriters_InJsonMode_ThrowInsteadOfPollutingStdout()
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: true, writer);

        Assert.Throws<InvalidOperationException>(() => output.WriteLine("state: local"));
        Assert.Throws<InvalidOperationException>(() => output.WriteField("key provider", "native"));
        Assert.Throws<InvalidOperationException>(() => output.WriteWarning(new CliWarning("c", "m")));
        Assert.Equal(string.Empty, writer.ToString());
    }

    [Fact]
    public void WriteSuccess_InHumanMode_ThrowsBecauseCommandsRenderLines()
    {
        StringWriter writer = new();
        CommandOutput output = new(isJson: false, writer);

        Assert.Throws<InvalidOperationException>(() => output.WriteSuccess(new { state = "local" }));
        Assert.Equal(string.Empty, writer.ToString());
    }
}
