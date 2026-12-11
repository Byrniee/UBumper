using FluentValidation;
using UBumper.Abstractions.Startup.SyncStartAtLogin;

namespace UBumper.Application.Startup.SyncStartAtLogin;

/// <summary>
/// Validates <see cref="SyncStartAtLoginRequest"/>. The request has no fields, so any instance is valid.
/// </summary>
internal sealed class SyncStartAtLoginValidator : AbstractValidator<SyncStartAtLoginRequest>
{
}
