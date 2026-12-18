namespace UBumper.Domain.Results;

/// <summary>
/// The kind of an expected failure returned by a gateway or use case.
/// </summary>
public enum ErrorKind
{
    /// <summary>
    /// The operation failed for a reason no more specific kind covers.
    /// </summary>
    Failed = 0,

    /// <summary>
    /// The Unity CLI (<c>unity</c>) could not be found or started.
    /// </summary>
    CliNotFound = 1,

    /// <summary>
    /// What the operation names does not exist: an editor, a release, a project or a file.
    /// </summary>
    NotFound = 2,

    /// <summary>
    /// The request was rejected as invalid, for example an unknown option or a malformed value.
    /// </summary>
    InvalidRequest = 3,

    /// <summary>
    /// The operation did not finish in time.
    /// </summary>
    Timeout = 4,

    /// <summary>
    /// The operation ran, but its output could not be understood.
    /// </summary>
    InvalidOutput = 5,

    /// <summary>
    /// Another install holds the install lock; trying again later can succeed.
    /// </summary>
    Busy = 6,

    /// <summary>
    /// A required service could not be reached over the network.
    /// </summary>
    NetworkUnavailable = 7,

    /// <summary>
    /// A module to install has licence terms that the user has not accepted. Retrying with the terms accepted
    /// can succeed, but only once the user has accepted them.
    /// </summary>
    LicenceAcceptanceRequired = 8,

    /// <summary>
    /// The user cancelled the operation.
    /// </summary>
    Cancelled = 9,

    /// <summary>
    /// The operation needs administrator rights that this run does not have and could not get.
    /// </summary>
    ElevationRequired = 10,
}
