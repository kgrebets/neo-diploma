namespace BuyKo.Data.Entities;

/// <summary>Registered BuyKo user. Table <c>users</c>.</summary>
public sealed class UserEntity
{
    public int Id { get; set; }

    /// <summary>Normalized email (trimmed, lower-case); unique.</summary>
    public required string Email { get; set; }

    /// <summary>Display name shown in the profile and header.</summary>
    public required string Name { get; set; }

    /// <summary>Password hash in the format produced by the services layer; never the plain password.</summary>
    public required string PasswordHash { get; set; }

    public UserRole Role { get; set; } = UserRole.User;

    public required DateTimeOffset CreatedAt { get; set; }
}

public enum UserRole
{
    User,

    /// <summary>Can use the admin endpoints (imports, matching).</summary>
    Admin,
}
