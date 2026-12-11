using Microsoft.Extensions.Logging.Abstractions;
using UBumper.Persistence.Files;
using UBumper.Persistence.Tests.TestSupport;

namespace UBumper.Persistence.Tests.Files;

public sealed class LockFileSingleInstanceGuardTests
{
    [Fact]
    public void TryAcquire_ReturnsTrue_WhenNoOtherCopyHoldsTheLock()
    {
        // Arrange
        using TempDirectory temp = new();
        using LockFileSingleInstanceGuard guard = new(temp.AppData, NullLogger<LockFileSingleInstanceGuard>.Instance);

        // Act
        bool acquired = guard.TryAcquire();

        // Assert
        Assert.True(acquired);
        Assert.True(File.Exists(temp.File(LockFileSingleInstanceGuard.FileName)));
    }

    [Fact]
    public void TryAcquire_ReturnsFalse_WhenAnotherCopyHoldsTheLock()
    {
        // Arrange
        using TempDirectory temp = new();
        using LockFileSingleInstanceGuard first = new(temp.AppData, NullLogger<LockFileSingleInstanceGuard>.Instance);
        using LockFileSingleInstanceGuard second = new(temp.AppData, NullLogger<LockFileSingleInstanceGuard>.Instance);
        first.TryAcquire();

        // Act
        bool acquired = second.TryAcquire();

        // Assert
        Assert.False(acquired);
    }

    [Fact]
    public void TryAcquire_ReturnsTrue_WhenTheOtherCopyHasReleasedTheLock()
    {
        // Arrange
        using TempDirectory temp = new();
        using LockFileSingleInstanceGuard second = new(temp.AppData, NullLogger<LockFileSingleInstanceGuard>.Instance);
        using (LockFileSingleInstanceGuard first = new(temp.AppData, NullLogger<LockFileSingleInstanceGuard>.Instance))
        {
            first.TryAcquire();
        }

        // Act
        bool acquired = second.TryAcquire();

        // Assert
        Assert.True(acquired);
    }

    [Fact]
    public void TryAcquire_CreatesTheFolder_WhenItDoesNotExistYet()
    {
        // Arrange
        using TempDirectory temp = new();
        AppDataDirectory nested = new(Path.Combine(temp.Path, "new-folder"));
        using LockFileSingleInstanceGuard guard = new(nested, NullLogger<LockFileSingleInstanceGuard>.Instance);

        // Act
        bool acquired = guard.TryAcquire();

        // Assert
        Assert.True(acquired);
        Assert.True(Directory.Exists(nested.Path));
    }
}
