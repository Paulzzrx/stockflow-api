namespace StockFlow.Domain.Common;

public interface IAuditable
{
    DateTime CreatedAt { get; }

    string? CreatedBy { get; }

    DateTime? UpdatedAt { get; }

    string? UpdatedBy { get; }

    void MarkCreated(DateTime createdAt, string? createdBy);

    void MarkUpdated(DateTime updatedAt, string? updatedBy);
}
