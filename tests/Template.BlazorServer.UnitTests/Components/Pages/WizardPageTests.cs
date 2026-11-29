namespace Template.BlazorServer.Components.Pages;

using Bunit;

using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

using MudBlazor;

using Template.BlazorServer.Host.Components.Pages;

public sealed class WizardPageTests : MudBlazorTestBase
{
    public WizardPageTests()
    {
        AddAuthorization().SetAuthorized("user");
        Services.AddSingleton<IDataProtectionProvider>(new EphemeralDataProtectionProvider());
        Services.AddScoped(static p => new ProtectedLocalStorage(p.GetRequiredService<IJSRuntime>(), p.GetRequiredService<IDataProtectionProvider>()));
    }

    [Fact]
    public void NextWithEmptyAccountShowsErrors()
    {
        // Arrange
        var cut = Render<WizardPage>();

        // Act
        Click(cut, "次へ");

        // Assert
        cut.WaitForAssertion(() => Assert.Contains("メールアドレスを入力してください。", cut.Markup, StringComparison.Ordinal));
        Assert.Contains("アカウント", ActiveStep(cut), StringComparison.Ordinal);
    }

    [Fact]
    public void BackKeepsAccountInput()
    {
        // Arrange
        var cut = Render<WizardPage>();
        FillAccount(cut);
        Click(cut, "次へ");
        cut.WaitForAssertion(() => Assert.Contains("プロフィール", ActiveStep(cut), StringComparison.Ordinal));

        // Act
        Click(cut, "戻る");

        // Assert
        cut.WaitForAssertion(() => Assert.Contains("アカウント", ActiveStep(cut), StringComparison.Ordinal));
        Assert.Equal("user@example.com", cut.FindAll("input")[0].GetAttribute("value"));
    }

    [Fact]
    public void LaterStepHeaderIsIgnored()
    {
        // Arrange
        var cut = Render<WizardPage>();

        // Act
        cut.FindAll("button[role='tab']")[2].Click();

        // Assert
        Assert.Contains("アカウント", ActiveStep(cut), StringComparison.Ordinal);
    }

    [Fact]
    public void SavedDraftIsRestored()
    {
        // Arrange
        var first = Render<WizardPage>();
        FillAccount(first);
        Click(first, "次へ");
        first.WaitForAssertion(() => Assert.Contains("プロフィール", ActiveStep(first), StringComparison.Ordinal));
        first.FindAll("input")[0].Input("山田 太郎");
        Click(first, "下書きを保存");
        var saved = (string)JSInterop.Invocations["localStorage.setItem"].Single().Arguments[1]!;
        JSInterop.Setup<string>("localStorage.getItem", "wizard.draft").SetResult(saved);

        // Act
        var cut = Render<WizardPage>();

        // Assert
        cut.WaitForAssertion(() => Assert.Contains("プロフィール", ActiveStep(cut), StringComparison.Ordinal));
        Assert.Equal("山田 太郎", cut.FindAll("input")[0].GetAttribute("value"));
        Assert.Contains(Services.GetRequiredService<ISnackbar>().ShownSnackbars, static x => x.Message == "下書きを復元しました。");
    }

    private static void FillAccount(IRenderedComponent<WizardPage> cut)
    {
        cut.FindAll("input")[0].Input("user@example.com");
        cut.FindAll("input")[1].Input("user1");
    }

    private static void Click(IRenderedComponent<WizardPage> cut, string text) =>
        cut.FindAll("button").First(x => x.TextContent.Trim() == text).Click();

    private static string ActiveStep(IRenderedComponent<WizardPage> cut) =>
        cut.Find("button[role='tab'][aria-selected='true']").TextContent;
}
