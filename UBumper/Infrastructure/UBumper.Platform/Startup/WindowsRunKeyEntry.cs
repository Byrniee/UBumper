using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;
using UBumper.Domain.Results;
using UBumper.Domain.Startup;

namespace UBumper.Platform.Startup;

/// <summary>
/// The Windows start-at-login entry: a value in <c>HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run</c>
/// holding the quoted path of the U-Bumper executable.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsRunKeyEntry : IStartAtLoginEntry
{
    private readonly StartAtLoginOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="WindowsRunKeyEntry"/> class.
    /// </summary>
    /// <param name="options">The registry key and value name, and the executable.</param>
    public WindowsRunKeyEntry(StartAtLoginOptions options)
    {
        _options = options;
    }

    /// <inheritdoc />
    public Task<OperationResult<StartAtLoginEntryState>> GetStateAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_options.WindowsRunKeyPath, writable: false);
            object? value = key?.GetValue(_options.WindowsValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (value is null)
            {
                return Task.FromResult(OperationResult<StartAtLoginEntryState>.Success(StartAtLoginEntryState.None));
            }

            OperationResult<string> executable = _options.GetExecutablePath();
            bool isCurrent = executable.IsSuccess
                && value is string command
                && string.Equals(command, Quote(executable.Value), StringComparison.OrdinalIgnoreCase);
            return Task.FromResult(OperationResult<StartAtLoginEntryState>.Success(isCurrent ? StartAtLoginEntryState.Current : StartAtLoginEntryState.Stale));
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            return Task.FromResult(OperationResult<StartAtLoginEntryState>.Failure(ErrorKind.Failed, exception.Message));
        }
    }

    /// <inheritdoc />
    public Task<OperationResult> WriteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        OperationResult<string> executable = _options.GetExecutablePath();
        if (!executable.IsSuccess)
        {
            return Task.FromResult(OperationResult.Failure(executable.Error));
        }

        try
        {
            using RegistryKey key = Registry.CurrentUser.CreateSubKey(_options.WindowsRunKeyPath, writable: true);
            key.SetValue(_options.WindowsValueName, Quote(executable.Value), RegistryValueKind.String);
            return Task.FromResult(OperationResult.Success());
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            return Task.FromResult(OperationResult.Failure(ErrorKind.Failed, exception.Message));
        }
    }

    /// <inheritdoc />
    public Task<OperationResult> RemoveAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_options.WindowsRunKeyPath, writable: true);
            key?.DeleteValue(_options.WindowsValueName, throwOnMissingValue: false);
            return Task.FromResult(OperationResult.Success());
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            return Task.FromResult(OperationResult.Failure(ErrorKind.Failed, exception.Message));
        }
    }

    /// <summary>
    /// Quotes the executable path, so a path with spaces starts the right program.
    /// </summary>
    /// <param name="executablePath">The executable's full path.</param>
    /// <returns>The command line Windows runs.</returns>
    internal static string Quote(string executablePath)
    {
        return "\"" + executablePath + "\"";
    }

    private static bool IsRegistryFailure(Exception exception)
    {
        return exception is SecurityException or UnauthorizedAccessException or IOException;
    }
}
