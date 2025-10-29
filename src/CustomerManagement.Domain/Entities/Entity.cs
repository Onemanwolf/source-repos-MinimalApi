namespace CustomerManagement.Domain.Entities;

public abstract class Entity
{
    public string Id { get; protected set; } = Guid.NewGuid().ToString();
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; protected set; }

    protected void MarkAsModified()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}
