namespace UBumper.Desktop.ViewModels;

/// <summary>
/// The text a message window shows.
/// </summary>
/// <param name="Title">The heading and window title.</param>
/// <param name="Text">The message.</param>
internal sealed record MessageViewModel(string Title, string Text);
