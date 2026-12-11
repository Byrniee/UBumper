using Microsoft.Extensions.Logging;
using Moq;

namespace UBumper.Persistence.Tests.TestSupport;

/// <summary>
/// Checks what was logged through a mocked <see cref="ILogger{TCategoryName}"/>.
/// </summary>
internal static class LoggerMockExtensions
{
    public static void VerifyLogged<T>(this Mock<ILogger<T>> logger, LogLevel level, Times times)
    {
        logger.Verify(
            log => log.Log(
                level,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            times);
    }
}
