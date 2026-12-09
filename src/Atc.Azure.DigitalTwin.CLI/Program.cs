// ReSharper disable ConvertIfStatementToReturnStatement
namespace Atc.Azure.DigitalTwin.CLI;

public static class Program
{
    /// <summary>
    /// The NuGet package id of the tool, which the update check looks up.
    /// </summary>
    public const string PackageId = "atc-azure-digitaltwin";

    /// <summary>
    /// The environment variable that turns the start-up update check off (<c>1</c> or <c>true</c>).
    /// </summary>
    public const string NoUpdateCheckVariable = "ATC_AZURE_DIGITALTWIN_NO_UPDATE_CHECK";

    public static async Task<int> Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var startupArgs = args;
        args = SetHelpArgumentIfNeeded(args);

        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        var consoleLoggerConfiguration = new ConsoleLoggerConfiguration();
        configuration.GetRequiredSection("ConsoleLogger").Bind(consoleLoggerConfiguration);

        ProgramCsHelper.SetMinimumLogLevelIfNeeded(args, consoleLoggerConfiguration);

        if (ShouldWriteStartupHeader(startupArgs, System.Console.IsOutputRedirected))
        {
            await WriteStartupHeaderAsync(startupArgs);
        }

        var serviceCollection = ServiceCollectionFactory.Create(consoleLoggerConfiguration);

        var app = CommandAppFactory.Create(serviceCollection);
        app.ConfigureCommands();
        return await RunAsync(app, args);
    }

    /// <summary>
    /// Runs the command and returns its exit code: <see cref="ConsoleExitStatusCodes.Success"/> or
    /// <see cref="ConsoleExitStatusCodes.Failure"/>. Spectre returns a negative number for invalid arguments
    /// (an unknown option or a validation error), which is returned as <see cref="ConsoleExitStatusCodes.Failure"/>.
    /// </summary>
    /// <param name="app">The configured command application.</param>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="cancellationToken">A token that cancels the command.</param>
    /// <returns>The exit code.</returns>
    public static async Task<int> RunAsync(
        ICommandApp app,
        string[] args,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(app);

        var exitCode = await app.RunAsync(args, cancellationToken);
        return exitCode < 0
            ? ConsoleExitStatusCodes.Failure
            : exitCode;
    }

    /// <summary>
    /// Tells whether the banner and the update check are written before the command runs. They are written
    /// only to a terminal: not when the output is redirected (a pipe, a CI log, a coding agent) and not for
    /// <c>-v</c> or <c>--version</c>.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <param name="isOutputRedirected">Whether the standard output is redirected.</param>
    /// <returns><see langword="true"/> when the banner and the update check are written; otherwise <see langword="false"/>.</returns>
    public static bool ShouldWriteStartupHeader(
        string[] args,
        bool isOutputRedirected)
    {
        ArgumentNullException.ThrowIfNull(args);

        return !isOutputRedirected &&
               !args.Any(arg =>
                   arg.Equals(CommandConstants.ArgumentShortVersion, StringComparison.Ordinal) ||
                   arg.Equals(CommandConstants.ArgumentLongVersion, StringComparison.Ordinal));
    }

    /// <summary>
    /// The options of the start-up update check: the tool's package, its own opt-out variable and the version
    /// of the running tool.
    /// </summary>
    /// <returns>The options.</returns>
    public static CliUpdateCheckOptions CreateUpdateCheckOptions()
        => new(PackageId)
        {
            CurrentVersion = CliHelper.GetCurrentVersion(),
            OptOutEnvironmentVariable = NoUpdateCheckVariable,
        };

    /// <summary>
    /// The version of the running tool as the banner and <c>--version</c> show it: the informational version
    /// without the source revision, for example <c>3.0.0</c>.
    /// </summary>
    /// <returns>The version.</returns>
    public static string GetDisplayVersion()
        => typeof(Program).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion.Split('+')[0] ?? "dev";

    private static Task WriteStartupHeaderAsync(string[] args)
    {
        System.Console.OutputEncoding = Encoding.UTF8;

        StartupBanner.Print(GetDisplayVersion());

        // Best effort: nuget.org is asked within 2 seconds, and nothing is written when it does not answer,
        // for a development build, in CI (CI=true) or when ATC_AZURE_DIGITALTWIN_NO_UPDATE_CHECK is set.
        return CliUpdateCheckHelper.CheckForUpdatesAsync(args, CreateUpdateCheckOptions());
    }

    private static string[] SetHelpArgumentIfNeeded(string[] args)
    {
        if (args.Length == 0)
        {
            return [CommandConstants.ArgumentShortHelp];
        }

        return args;
    }
}