namespace UBumper.Abstractions.Startup.SyncStartAtLogin;

/// <summary>
/// Asks to make the operating system's start-at-login entry match the saved setting: create or repair it when the
/// setting is on, remove it when the setting is off.
/// </summary>
public sealed record SyncStartAtLoginRequest;
