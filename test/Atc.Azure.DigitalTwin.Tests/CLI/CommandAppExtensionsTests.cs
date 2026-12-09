namespace Atc.Azure.DigitalTwin.Tests.CLI;

public sealed class CommandAppExtensionsTests
{
    [Theory]
    [InlineData("-v")]
    [InlineData("--version")]
    public void ConfigureCommands_Version_PrintsTheVersionAndSucceeds(
        string argument)
    {
        // Arrange
        using var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(output) });
        var app = new CommandApp();
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        // Act
        var exitCode = app.Run([argument], TestContext.Current.CancellationToken);

        // Assert
        exitCode.Should().Be(0);
        output.ToString().Trim().Should().Be(Program.GetDisplayVersion());
    }

    [Fact]
    public void ConfigureCommands_UnknownOption_FailsAndNamesTheOption()
    {
        // Arrange
        using var output = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(output) });
        var app = new CommandApp();
        app.ConfigureCommands();
        app.Configure(config => config.ConfigureConsole(console));

        // Act
        var exitCode = app.Run(["model", "validate", "-d", "models", "--bogus"], TestContext.Current.CancellationToken);

        // Assert
        exitCode.Should().NotBe(0);
        output.ToString().Should().Contain("bogus");
    }
}