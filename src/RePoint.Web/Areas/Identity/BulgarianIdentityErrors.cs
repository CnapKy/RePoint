using Microsoft.AspNetCore.Identity;

namespace RePoint.Web.Areas.Identity;

public sealed class BulgarianIdentityErrors : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string name) =>
        new() { Code = nameof(DuplicateUserName), Description = "Вече има акаунт с този имейл." };

    public override IdentityError DuplicateEmail(string email) =>
        new() { Code = nameof(DuplicateEmail), Description = "Вече има акаунт с този имейл." };

    public override IdentityError InvalidUserName(string? name) =>
        new() { Code = nameof(InvalidUserName), Description = "Имейлът съдържа символи, които не се поддържат." };

    public override IdentityError PasswordTooShort(int length) =>
        new() { Code = nameof(PasswordTooShort), Description = $"Паролата трябва да съдържа поне {length} знака." };

    public override IdentityError PasswordRequiresDigit() =>
        new() { Code = nameof(PasswordRequiresDigit), Description = "Добави поне една цифра към паролата." };

    public override IdentityError PasswordRequiresLower() =>
        new() { Code = nameof(PasswordRequiresLower), Description = "Добави поне една малка латинска буква към паролата." };

    public override IdentityError PasswordRequiresUpper() =>
        new() { Code = nameof(PasswordRequiresUpper), Description = "Добави поне една главна латинска буква към паролата." };

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        new() { Code = nameof(PasswordRequiresNonAlphanumeric), Description = "Добави поне един специален знак към паролата." };
}
