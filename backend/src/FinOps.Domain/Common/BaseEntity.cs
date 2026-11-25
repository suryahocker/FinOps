namespace FinOps.Domain.Common;

/// <summary>Identity for every persisted entity.</summary>
public abstract class BaseEntity
{
    public int Id { get; protected set; }

    public bool IsTransient
    {
        get { return Id == 0; }
    }
}
