using System.Reflection;
using System.Text.Json;
using Garmin.Cli.Auth;
using Garmin.Cli.Commands;
using Garmin.Cli.Output;
using Garmin.Cli.Storage;
using Garmin.Core;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console.Cli;

namespace Garmin.Cli;

/// <summary>
/// Wires the CLI runtime (decisions D005/D012): builds the service graph, bridges Microsoft
/// dependency injection into Spectre.Console.Cli, strips the global <c>--json</c> flag before
/// Spectre sees the arguments, registers the assembly version for the global <c>--version</c>
/// option (RD02), runs the command tree and maps every escaping exception to the documented
/// exit-code contract (D013).
/// </summary>
/// <remarks>
/// All host-dependent values (environment, clock, interactivity, prompts, HTTP, native store)
/// arrive through the constructor so tests substitute fakes; the composition root (Program.cs)
/// supplies the production values.
/// </remarks>
internal sealed class CliApplication
{
    private readonly string _dataDirectory;
    private readonly HttpClient _httpClient;
    private readonly Func<string, string?> _readEnvironment;
    private readonly TimeProvider _timeProvider;
    private readonly bool _isInteractive;
    private readonly Func<string, string> _readSecret;
    private readonly INativeTokenStore? _nativeTokenStore;
    private readonly string? _configDirectory;
    private readonly TextWriter _output;

    /// <summary>Creates a new instance; every argument except the optional seams is required.</summary>
    public CliApplication(
        string dataDirectory,
        HttpClient httpClient,
        Func<string, string?> readEnvironment,
        TimeProvider timeProvider,
        bool isInteractive,
        Func<string, string> readSecret,
        INativeTokenStore? nativeTokenStore = null,
        string? configDirectory = null,
        TextWriter? output = null
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(dataDirectory);
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(readEnvironment);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(readSecret);
        _dataDirectory = dataDirectory;
        _httpClient = httpClient;
        _readEnvironment = readEnvironment;
        _timeProvider = timeProvider;
        _isInteractive = isInteractive;
        _readSecret = readSecret;
        _nativeTokenStore = nativeTokenStore;
        _configDirectory = configDirectory;
        _output = output ?? Console.Out;
    }

    /// <summary>Runs one CLI invocation and returns the process exit code (D013).</summary>
    public async Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        // The global --json flag is stripped before Spectre sees the arguments (D013).
        bool isJson = args.Any(argument => string.Equals(argument, "--json", StringComparison.Ordinal));
        string[] commandArgs =
        [
            .. args.Where(argument => !string.Equals(argument, "--json", StringComparison.Ordinal)),
        ];

        CommandOutput output = new(isJson, _output);
        try
        {
            using LocalStore store = new(_dataDirectory);
            using ServiceRegistrar registrar = new();

            GarminAuthClient authClient = new(_httpClient);
            FileTokenKey fileTokenKey =
                _configDirectory != null
                    ? new FileTokenKey(store.DatabasePath, _configDirectory)
                    : new FileTokenKey(store.DatabasePath);
            TokenKeys tokenKeys =
                _nativeTokenStore != null
                    ? new TokenKeys(
                        fileTokenKey,
                        () => _readEnvironment(TokenKeys.EnvironmentKeyVariable),
                        () => _nativeTokenStore
                    )
                    : new TokenKeys(fileTokenKey);
            LocalAuth localAuth = new(
                store,
                tokenKeys,
                authClient,
                _readEnvironment,
                _timeProvider,
                allowInteractivePrompt: _isInteractive && !isJson,
                _readSecret
            );

            registrar.Services.AddSingleton(_httpClient);
            registrar.Services.AddSingleton(_readEnvironment);
            registrar.Services.AddSingleton(_timeProvider);
            registrar.Services.AddSingleton(store);
            registrar.Services.AddSingleton(output);
            registrar.Services.AddSingleton(authClient);
            registrar.Services.AddSingleton(localAuth);
            registrar.Services.AddSingleton<IGarminTokenProvider>(localAuth);
            registrar.Services.AddSingleton(_ => new GarminClient(_httpClient, localAuth));

            CommandApp app = new(registrar);
            app.Configure(config =>
            {
                // Exception handling belongs to the D013 contract, not to Spectre's renderer.
                config.Settings.PropagateExceptions = true;
                config.Settings.ApplicationName = "garmin";

                // Spectre answers the global --version option before any command executes (RD02).
                config.SetApplicationVersion(ResolveApplicationVersion());
                CommandTree.Register(config);
            });

            return await app.RunAsync(commandArgs, cancellationToken);
        }
#pragma warning disable CA1031 // The D013 contract maps EVERY escaping exception to an exit code; a narrow catch here would crash the CLI with a stack trace instead.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            return output.WriteFailure(exception);
        }
    }

    /// <summary>
    /// The version the global <c>--version</c> option reports (RD02): the assembly's
    /// <see cref="AssemblyInformationalVersionAttribute"/> with any <c>+sourceRevision</c> suffix
    /// removed, so <c>dotnet publish -p:Version=X.Y.Z</c> yields an executable that prints
    /// exactly X.Y.Z.
    /// </summary>
    internal static string ResolveApplicationVersion()
    {
        string? informationalVersion = typeof(CliApplication)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;
        return VersionWithoutSourceRevision(informationalVersion);
    }

    /// <summary>
    /// Strips the <c>+sourceRevision</c> suffix from an informational version. The SDK always
    /// emits the attribute when <c>Version</c> is set, so a missing or empty value means a broken
    /// build; it fails through the D013 contract (one clean error line, no stack trace) instead of
    /// degrading to a version-less CLI, because the release pipeline validates <c>--version</c>.
    /// </summary>
    internal static string VersionWithoutSourceRevision(string? informationalVersion)
    {
        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            throw new InvalidOperationException(
                "The garmin assembly has no informational version; rebuild with -p:Version=<version>."
            );
        }

        int sourceRevisionSeparator = informationalVersion.IndexOf('+');
        return sourceRevisionSeparator < 0 ? informationalVersion : informationalVersion[..sourceRevisionSeparator];
    }

    /// <summary>
    /// Tiny Spectre.Console.Cli ⇄ Microsoft.Extensions.DependencyInjection bridge (architecture
    /// §3.3): Spectre registers and resolves command types through it; the container creates the
    /// instances. Instance-registered services stay caller-owned (the container disposes only
    /// what it created).
    /// </summary>
    private sealed class ServiceRegistrar : ITypeRegistrar, IDisposable
    {
        private readonly IServiceCollection _services = new ServiceCollection();
        private ServiceProvider? _provider;

        /// <summary>The underlying collection; application services are registered here before <see cref="Build"/>.</summary>
        public IServiceCollection Services => _services;

        public void Register(Type service, Type implementation) => _services.AddTransient(service, implementation);

        public void RegisterInstance(Type service, object implementation) =>
            _services.AddSingleton(service, implementation);

        public void RegisterLazy(Type service, Func<object> factory) => _services.AddSingleton(service, _ => factory());

        public ITypeResolver Build()
        {
            _provider ??= _services.BuildServiceProvider();
            return new ServiceResolver(_provider);
        }

        public void Dispose() => _provider?.Dispose();
    }

    /// <summary>
    /// Resolves registered services from the container; Spectre also resolves settings types
    /// through it, so concrete settings classes with a parameterless constructor are created
    /// directly and everything else must be registered.
    /// </summary>
    private sealed class ServiceResolver : ITypeResolver
    {
        private readonly IServiceProvider _provider;

        public ServiceResolver(IServiceProvider provider) => _provider = provider;

        public object? Resolve(Type? serviceType)
        {
            if (serviceType == null)
            {
                return null;
            }

            object? service = _provider.GetService(serviceType);
            if (service != null)
            {
                return service;
            }

            if (
                serviceType is { IsClass: true, IsAbstract: false }
                && serviceType.GetConstructor(Type.EmptyTypes) != null
            )
            {
                return Activator.CreateInstance(serviceType);
            }

            throw new InvalidOperationException($"The CLI service container has no registration for '{serviceType}'.");
        }
    }
}
