namespace FinOps.Shared.Enums;

/// <summary>Audit event catalogue referenced by FR-AUD-001.</summary>
public static class AuditAction
{
    public const string Created = "Created";
    public const string Updated = "Updated";
    public const string Deleted = "Deleted";
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string Posted = "Posted";
    public const string Reversed = "Reversed";
    public const string Voided = "Voided";
    public const string LoggedIn = "LoggedIn";
    public const string LoginFailed = "LoginFailed";
    public const string LoggedOut = "LoggedOut";
    public const string PasswordChanged = "PasswordChanged";
    public const string PasswordReset = "PasswordReset";
    public const string Activated = "Activated";
    public const string Deactivated = "Deactivated";
    public const string RolesChanged = "RolesChanged";
    public const string PeriodClosed = "PeriodClosed";
    public const string PeriodReopened = "PeriodReopened";
    public const string SelfApprovalBlocked = "SelfApprovalBlocked";
}
