using UBumper.Domain.Results;

namespace UBumper.Abstractions.Handlers;

/// <summary>
/// Handles one use case: validates the request, then carries it out.
/// </summary>
/// <typeparam name="TRequest">The request type.</typeparam>
/// <typeparam name="TResponse">The response type.</typeparam>
public interface IRequestHandler<in TRequest, TResponse>
{
    /// <summary>
    /// Handles a request.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    /// <returns>The response, or the failure (<see cref="ErrorKind.InvalidRequest"/> when the request is invalid).</returns>
    Task<OperationResult<TResponse>> HandleAsync(TRequest request, CancellationToken cancellationToken);
}
