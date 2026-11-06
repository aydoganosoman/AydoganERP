using System;

namespace Identity.Domain.Entities;

public class Permission
{
    public string Code { get; private set; } = null!; // e.g. "product.create", "invoice.view"
    public string Description { get; private set; } = null!;

    // EF Core Constructor
    private Permission() { }

    public Permission(string code, string description)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Code cannot be empty.", nameof(code));
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description cannot be empty.", nameof(description));

        Code = code.ToLowerInvariant().Trim();
        Description = description;
    }
}
