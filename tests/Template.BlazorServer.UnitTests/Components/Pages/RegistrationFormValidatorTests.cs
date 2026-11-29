namespace Template.BlazorServer.Components.Pages;

using Template.BlazorServer.Host.Components.Pages;

public sealed class RegistrationFormValidatorTests
{
    [Fact]
    public void ValidateValidFormReturnsValid()
    {
        // Arrange
        var validator = new WizardPage.RegistrationFormValidator();
        var form = new WizardPage.RegistrationForm { Email = "user@example.com", UserName = "user1", FullName = "山田 太郎" };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateEmptyEmailReturnsOneError()
    {
        // Arrange
        var validator = new WizardPage.RegistrationFormValidator();
        var form = new WizardPage.RegistrationForm { Email = string.Empty, UserName = "user1", FullName = "山田 太郎" };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.Equal("メールアドレスを入力してください。", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void ValidateInvalidEmailReturnsInvalid()
    {
        // Arrange
        var validator = new WizardPage.RegistrationFormValidator();
        var form = new WizardPage.RegistrationForm { Email = "user", UserName = "user1", FullName = "山田 太郎" };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.Equal("メールアドレスの形式で入力してください。", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void ValidateTooLongUserNameReturnsInvalid()
    {
        // Arrange
        var validator = new WizardPage.RegistrationFormValidator();
        var form = new WizardPage.RegistrationForm { Email = "user@example.com", UserName = new string('a', 21), FullName = "山田 太郎" };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidateEmptyFullNameReturnsInvalid()
    {
        // Arrange
        var validator = new WizardPage.RegistrationFormValidator();
        var form = new WizardPage.RegistrationForm { Email = "user@example.com", UserName = "user1", FullName = string.Empty };

        // Act
        var result = validator.Validate(form);

        // Assert
        Assert.False(result.IsValid);
    }
}
