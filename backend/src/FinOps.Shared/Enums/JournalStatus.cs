namespace FinOps.Shared.Enums;

/// <summary>Journal lifecycle defined by business rule BR-002.</summary>
public enum JournalStatus : byte
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Posted = 3
}
