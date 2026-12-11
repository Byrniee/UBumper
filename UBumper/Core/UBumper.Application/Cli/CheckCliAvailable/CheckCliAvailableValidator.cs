using FluentValidation;
using UBumper.Abstractions.Cli.CheckCliAvailable;

namespace UBumper.Application.Cli.CheckCliAvailable;

/// <summary>
/// Validates <see cref="CheckCliAvailableRequest"/>. The request has no fields, so any instance is valid.
/// </summary>
internal sealed class CheckCliAvailableValidator : AbstractValidator<CheckCliAvailableRequest>
{
}
