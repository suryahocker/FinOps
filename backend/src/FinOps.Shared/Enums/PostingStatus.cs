namespace FinOps.Shared.Enums;

/// <summary>
/// Lifecycle of a document that is posted the moment it is recorded: a customer receipt or a
/// bank transaction. Neither travels an approval path, so there is no draft state.
/// </summary>
public enum PostingStatus : byte
{
    Posted = 0,
    Voided = 1
}
