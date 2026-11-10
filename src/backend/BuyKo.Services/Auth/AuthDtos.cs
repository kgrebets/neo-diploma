namespace BuyKo.Services.Auth;

/// <summary>Signed-in user as the client sees it.</summary>
public sealed record UserDto(int Id, string Email, string Name);

public sealed record RegisterCommand(string Email, string Password, string Name);

/// <summary>Outcome of a registration: the new user, or <see cref="EmailTaken"/>.</summary>
public sealed record RegisterResult(UserDto? User)
{
    public bool EmailTaken => User is null;

    public static RegisterResult Success(UserDto user) => new(user);

    public static RegisterResult DuplicateEmail() => new((UserDto?)null);
}
