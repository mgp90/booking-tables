using Microsoft.AspNetCore.Identity;
using static BookingTables.Text;

namespace BookingTables.Components.Account;

/// <summary>The account errors people can run into when registering or changing a password, in their language.</summary>
public sealed class LocalizedIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), T("There is already an account for {0}.", userName));
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), T("There is already an account for {0}.", email));
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), T("{0} is not a valid email address.", email));
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), T("{0} is not a valid email address.", userName));
    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), T("Incorrect password."));
    public override IdentityError InvalidToken() => Error(nameof(InvalidToken), T("This link is invalid or has expired."));
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), T("Passwords must be at least {0} characters.", length));
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) => Error(nameof(PasswordRequiresUniqueChars), T("Passwords must use at least {0} different characters.", uniqueChars));
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), T("Passwords must have at least one symbol, such as ! or #."));
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), T("Passwords must have at least one digit (0-9)."));
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), T("Passwords must have at least one lowercase letter (a-z)."));
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), T("Passwords must have at least one uppercase letter (A-Z)."));

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
