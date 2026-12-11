using UBumper.Domain.Editors;
using UBumper.UnityCli.Json;
using UBumper.UnityCli.Streaming;

namespace UBumper.UnityCli.Tests.Streaming;

public sealed class InstallProgressReaderTests
{
    [Fact]
    public void Read_DropsTheQueuedFrame_WhenItComesBetweenTwoInstallers()
    {
        // Arrange
        InstallProgressReader reader = new();
        reader.Read(Frame("install", 83, "Installing 6000.3.30f1-x86_64..."));

        // Act
        InstallProgress? queued = reader.Read(Frame("download", 100, "Queued..."));

        // Assert
        Assert.Null(queued);
    }

    [Fact]
    public void Read_KeepsADownloadAt100_WhenNothingHasInstalledYet()
    {
        // Arrange
        InstallProgressReader reader = new();

        // Act
        InstallProgress? validating = reader.Read(Frame("download", 100, "Validating..."));

        // Assert
        Assert.Equal(new InstallProgress(InstallPhase.Downloading, 100, "Validating..."), validating);
    }

    [Fact]
    public void Read_GivesTheInstallPhaseNoPercentage_WhenTheCliHoldsItAtAFixedValue()
    {
        // Arrange
        InstallProgressReader reader = new();

        // Act
        InstallProgress? installing = reader.Read(Frame("install", 83, "Installing Web Build Support..."));

        // Assert
        Assert.Equal(new InstallProgress(InstallPhase.Installing, null, "Installing Web Build Support..."), installing);
    }

    [Fact]
    public void Read_ReportsTheEndAsInstalledAt100_WhenTheLastFrameHasNoPhase()
    {
        // Arrange
        InstallProgressReader reader = new();

        // Act
        InstallProgress? done = reader.Read(Frame(null, 100, "Install complete"));

        // Assert
        Assert.Equal(new InstallProgress(InstallPhase.Installing, 100, "Install complete"), done);
    }

    private static NdjsonFrameDto Frame(string? phase, double pct, string message)
    {
        return new NdjsonFrameDto { Type = "progress", Phase = phase, Pct = pct, Msg = message };
    }
}
