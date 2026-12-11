using FluentValidation;
using FluentValidation.Results;
using UBumper.Abstractions.Cli.CheckCliAvailable;
using UBumper.Abstractions.Handlers;
using UBumper.Application.Mapping;
using UBumper.Domain.Cli;
using UBumper.Domain.Results;

namespace UBumper.Application.Cli.CheckCliAvailable;

/// <summary>
/// Works out whether the Unity CLI is installed and recent enough (<see cref="MinimumVersion"/> or later).
/// </summary>
internal sealed class CheckCliAvailableHandler : IRequestHandler<CheckCliAvailableRequest, CheckCliAvailableResponse>
{
    /// <summary>
    /// The oldest CLI version U-Bumper supports.
    /// </summary>
    internal static readonly Version MinimumVersion = new(1, 3);

    private readonly IValidator<CheckCliAvailableRequest> _validator;
    private readonly IUnityCliVersionReader _versionReader;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckCliAvailableHandler"/> class.
    /// </summary>
    /// <param name="validator">Validates the request.</param>
    /// <param name="versionReader">Reads the CLI's version.</param>
    public CheckCliAvailableHandler(IValidator<CheckCliAvailableRequest> validator, IUnityCliVersionReader versionReader)
    {
        _validator = validator;
        _versionReader = versionReader;
    }

    /// <inheritdoc />
    public async Task<OperationResult<CheckCliAvailableResponse>> HandleAsync(CheckCliAvailableRequest request, CancellationToken cancellationToken)
    {
        ValidationResult validation = await _validator.ValidateAsync(request, cancellationToken).ConfigureAwait(false);
        if (!validation.IsValid)
        {
            return OperationResult<CheckCliAvailableResponse>.Failure(validation.MapToOperationError());
        }

        OperationResult<Version> version = await _versionReader.GetVersionAsync(cancellationToken).ConfigureAwait(false);
        if (!version.IsSuccess)
        {
            return version.Error.Kind == ErrorKind.CliNotFound
                ? OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(CliAvailability.NotFound, null, MinimumVersion))
                : OperationResult<CheckCliAvailableResponse>.Failure(version.Error);
        }

        CliAvailability availability = version.Value < MinimumVersion ? CliAvailability.TooOld : CliAvailability.Available;
        return OperationResult<CheckCliAvailableResponse>.Success(new CheckCliAvailableResponse(availability, version.Value, MinimumVersion));
    }
}
