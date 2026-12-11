using FluentValidation;
using UBumper.Abstractions.Preferences.GetPreferences;

namespace UBumper.Application.Preferences.GetPreferences;

/// <summary>
/// Validates <see cref="GetPreferencesRequest"/>. The request has no fields, so any instance is valid.
/// </summary>
internal sealed class GetPreferencesValidator : AbstractValidator<GetPreferencesRequest>
{
}
