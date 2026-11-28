namespace StockFlow.Domain.Common;

public abstract class AuditableEntity : Entity, IAuditable
{
    public DateTime CreatedAt { get; private set; }

    public string? CreatedBy { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public string? UpdatedBy { get; private set; }

    public void MarkCreated(DateTime createdAt, string? createdBy)
    {
        CreatedAt = createdAt;
        CreatedBy = createdBy;
    }

    public void MarkUpdated(DateTime updatedAt, string? updatedBy)
    {
        UpdatedAt = updatedAt;
        UpdatedBy = updatedBy;
    }
}
