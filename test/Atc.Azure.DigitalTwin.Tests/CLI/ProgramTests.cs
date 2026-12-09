namespace Atc.Azure.DigitalTwin.Tests.CLI;

/// <summary>
/// When the start-up banner and update check are written: only to a terminal, and never for the version.
/// </summary>
public sealed class ProgramTests
{
    [Theory]
    [InlineData]
    [InlineData("-h")]
    [InlineData("model", "validate", "-d", "models")]
    [InlineData("query", "--tenantId", "tenant", "-a", "https://adt.example.com", "-q", "SELECT * FROM DIGITALTWINS")]
    [InlineData("twin", "create", "-t", "twin-1", "-m", "dtmi:com:example:Thing;1", "--jsonPayload", "{}")]
    [InlineData("twin", "update", "-t", "twin-1", "--jsonPatch", "[]")]
    [InlineData("telemetry", "publish", "-t", "twin-1", "-p", "{}")]
    [InlineData("model", "get", "all", "--verbose")]
    public void ShouldWriteStartupHeader_Terminal_IsTrue(params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: false).Should().BeTrue();

    [Theory]
    [InlineData]
    [InlineData("-h")]
    [InlineData("model", "validate", "-d", "models")]
    [InlineData("query", "-q", "SELECT * FROM DIGITALTWINS")]
    public void ShouldWriteStartupHeader_RedirectedOutput_IsFalse(
        params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: true).Should().BeFalse();

    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public void ShouldWriteStartupHeader_Version_IsFalse(params string[] args)
        => Program.ShouldWriteStartupHeader(args, isOutputRedirected: false).Should().BeFalse();

    [Fact]
    public void CreateUpdateCheckOptions_UsesThePackageAndItsOptOutVariable()
    {
        // Act
        var options = Program.CreateUpdateCheckOptions();

        // Assert
        options.PackageId.Should().Be("atc-azure-digitaltwin");
        options.OptOutEnvironmentVariable.Should().Be("ATC_AZURE_DIGITALTWIN_NO_UPDATE_CHECK");
        options.CurrentVersion.Should().NotBeNull();
    }

    [Fact]
    public void GetDisplayVersion_IsTheVersionWithoutTheSourceRevision()
        => Program.GetDisplayVersion().Should().NotBeNullOrEmpty().And.NotContain("+");

    [Theory]
    [InlineData("Unknown option 'bogus'", "model", "validate", "-d", "models", "--bogus")]
    [InlineData("--directoryPath is not set.", "model", "validate")]
    [InlineData("--tenantId is not set.", "twin", "get", "-t", "twin-1")]
    public async Task RunAsync_InvalidArguments_ReturnsFailure(
        string expectedError,
        params string[] args)
    {
        // Arrange
        using var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(output) });
        var app = CommandAppFactory.Create(new ServiceCollection());
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        // Act
        var exitCode = await app.RunAsync(args, TestContext.Current.CancellationToken);

        // Assert
        exitCode.Should().Be(ConsoleExitStatusCodes.Failure);
        output.ToString().Should().Contain(expectedError);
    }
}