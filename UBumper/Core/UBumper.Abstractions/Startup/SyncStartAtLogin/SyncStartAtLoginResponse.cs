namespace UBumper.Abstractions.Startup.SyncStartAtLogin;

/// <summary>
/// The start-at-login entry after the sync.
/// </summary>
/// <param name="StartAtLogin">Whether U-Bumper now starts at login, as the setting says.</param>
/// <param name="Changed">Whether the entry had to be created, repaired or removed.</param>
public sealed record SyncStartAtLoginResponse(bool StartAtLogin, bool Changed);
