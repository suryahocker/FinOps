namespace FinOps.Shared.Constants;

/// <summary>
/// The four approved MVP roles (decision A-3). Granular permissions are deliberately out of scope;
/// maker-checker is enforced in the domain, not by a permission table.
/// </summary>
public static class ApplicationRoles
{
    public const string Admin = "Admin";
    public const string Controller = "Controller";
    public const string Accountant = "Accountant";
    public const string Viewer = "Viewer";

    /// <summary>Roles permitted to approve, post, reverse and close periods.</summary>
    public const string ControllerOnly = Controller;

    /// <summary>Roles permitted to record financial transactions.</summary>
    public const string DataEntry = Controller + "," + Accountant;

    /// <summary>Every authenticated role, used for read-only endpoints.</summary>
    public const string All = Admin + "," + Controller + "," + Accountant + "," + Viewer;

    /// <summary>Roles permitted to read financial data.</summary>
    public const string FinanceRead = Controller + "," + Accountant + "," + Viewer;

    public static readonly IReadOnlyList<string> AllRoles = new[] { Admin, Controller, Accountant, Viewer };
}
