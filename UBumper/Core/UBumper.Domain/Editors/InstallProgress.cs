namespace UBumper.Domain.Editors;

/// <summary>
/// One progress report from an editor install.
/// </summary>
/// <param name="Phase">The stage the install has reached.</param>
/// <param name="Percent">How far the whole install is, from 0 to 100, or <see langword="null"/> when unknown.</param>
/// <param name="Message">What is happening now, such as <c>Downloading 6000.3.30f1-x86_64, Web Build Support...</c>, when known.</param>
public sealed record InstallProgress(InstallPhase Phase, int? Percent, string? Message);
