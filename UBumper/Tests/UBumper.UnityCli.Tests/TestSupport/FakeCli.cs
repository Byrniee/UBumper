using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UBumper.Domain.Results;
using UBumper.UnityCli.Process;

namespace UBumper.UnityCli.Tests.TestSupport;

/// <summary>
/// A mocked <see cref="ICliRunner"/> that returns canned output and records the arguments it was given.
/// </summary>
internal sealed class FakeCli
{
    public FakeCli(int exitCode, string standardOutput, string standardError = "")
        : this(OperationResult<CliProcessResult>.Success(new CliProcessResult(exitCode, standardOutput, standardError)))
    {
    }

    public FakeCli(OperationResult<CliProcessResult> result)
    {
        Runner = new Mock<ICliRunner>();
        Runner
            .Setup(runner => runner.RunAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<string>, TimeSpan, CancellationToken>((arguments, timeout, _) =>
            {
                Arguments = arguments;
                Timeout = timeout;
            })
            .ReturnsAsync(result);
        Runner
            .Setup(runner => runner.RunStreamingAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<Action<string>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<string>, Action<string>, TimeSpan, CancellationToken>((arguments, onOutputLine, timeout, _) =>
            {
                Arguments = arguments;
                Timeout = timeout;
                IsStreaming = true;
                if (result.IsSuccess)
                {
                    foreach (string line in result.Value.StandardOutput.Split('\n'))
                    {
                        onOutputLine(line.TrimEnd('\r'));
                    }
                }
            })
            .ReturnsAsync(result);
        Runner
            .Setup(runner => runner.RunElevatedAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyList<string>, TimeSpan, CancellationToken>((arguments, _, _) => ElevatedArguments = arguments)
            .ReturnsAsync(() => ElevatedResult);
        Client = new UnityCliClient(Runner.Object, NullLogger<UnityCliClient>.Instance);
    }

    /// <summary>
    /// Gets or sets what an elevated run returns: exit code 0 unless a test sets it.
    /// </summary>
    public OperationResult<int> ElevatedResult { get; set; } = OperationResult<int>.Success(0);

    public IReadOnlyList<string>? ElevatedArguments { get; private set; }

    public Mock<ICliRunner> Runner { get; }

    public UnityCliClient Client { get; }

    public IReadOnlyList<string>? Arguments { get; private set; }

    public TimeSpan? Timeout { get; private set; }

    public bool IsStreaming { get; private set; }

    public static FakeCli FromFixture(string name, int exitCode = 0)
    {
        return new FakeCli(exitCode, Fixture.Read(name));
    }
}
