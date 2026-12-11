using FluentValidation;
using UBumper.Abstractions.Updates.ListHiddenUpdates;

namespace UBumper.Application.Updates.ListHiddenUpdates;

/// <summary>
/// Validates <see cref="ListHiddenUpdatesRequest"/>. The request has no fields, so any instance is valid.
/// </summary>
internal sealed class ListHiddenUpdatesValidator : AbstractValidator<ListHiddenUpdatesRequest>
{
}
