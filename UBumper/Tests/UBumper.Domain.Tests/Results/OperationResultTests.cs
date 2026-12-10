using UBumper.Domain.Results;

namespace UBumper.Domain.Tests.Results;

public sealed class OperationResultTests
{
    [Fact]
    public void Success_HasNoError_WhenCreated()
    {
        // Act
        OperationResult<int> result = OperationResult<int>.Success(42);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
        Assert.Null(result.Error);
        Assert.True(OperationResult.Success().IsSuccess);
    }

    [Fact]
    public void Failure_CarriesTheError_WhenCreated()
    {
        // Act
        OperationResult<string> typed = OperationResult<string>.Failure(ErrorKind.NotFound, "missing", "RELEASE_NOT_FOUND");
        OperationResult untyped = OperationResult.Failure(typed.Error!);

        // Assert
        Assert.False(typed.IsSuccess);
        Assert.Null(typed.Value);
        Assert.Equal(new OperationError(ErrorKind.NotFound, "missing", "RELEASE_NOT_FOUND"), typed.Error);
        Assert.False(untyped.IsSuccess);
        Assert.Same(typed.Error, untyped.Error);
    }
}
