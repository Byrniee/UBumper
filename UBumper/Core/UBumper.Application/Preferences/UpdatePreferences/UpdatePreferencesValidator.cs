using FluentValidation;
using UBumper.Abstractions.Preferences.UpdatePreferences;
using UBumper.Domain.Preferences;

namespace UBumper.Application.Preferences.UpdatePreferences;

/// <summary>
/// Validates <see cref="UpdatePreferencesRequest"/>: the poll interval must be between 1 hour and 7 days.
/// </summary>
internal sealed class UpdatePreferencesValidator : AbstractValidator<UpdatePreferencesRequest>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdatePreferencesValidator"/> class.
    /// </summary>
    public UpdatePreferencesValidator()
    {
        RuleFor(request => request.PollInterval)
            .InclusiveBetween(UserPreferences.MinimumPollInterval, UserPreferences.MaximumPollInterval)
            .WithMessage("Check for updates at least every 7 days and at most every hour.");
        RuleFor(request => request.DefaultUpgradeMode).IsInEnum().WithMessage("Unknown upgrade mode.");
        RuleFor(request => request.Theme).IsInEnum().WithMessage("Unknown theme.");
        RuleFor(request => request.AccentColour)
            .Must(UserPreferences.IsValidAccentColour)
            .WithMessage("The accent colour must be # followed by six hexadecimal digits, such as #1F7A69.");
    }
}
