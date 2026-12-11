using FluentValidation;
using UBumper.Abstractions.Updates.CheckForUpdates;

namespace UBumper.Application.Updates.CheckForUpdates;

/// <summary>
/// Validates <see cref="CheckForUpdatesRequest"/>. The request has no fields, so any instance is valid.
/// </summary>
internal sealed class CheckForUpdatesValidator : AbstractValidator<CheckForUpdatesRequest>
{
}
