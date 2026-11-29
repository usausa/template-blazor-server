namespace Template.BlazorServer;

using Microsoft.Playwright;

public sealed class WizardPageTests : E2ETestBase
{
    [Fact]
    public async Task WizardRegistersFromSavedDraft()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await Page.GotoAsync(factory.ServerAddress + "/wizard");
        await Expect(Page).ToHaveTitleAsync("Wizard");
        await Page.GetByLabel("メールアドレス").FillAsync("user@example.com");
        await Page.GetByLabel("ユーザー名").FillAsync("user1");
        await ClickAsync("次へ");
        await Page.GetByLabel("氏名").FillAsync("山田 太郎");
        await ClickAsync("下書きを保存");
        await Expect(Page.GetByText("下書きを保存しました。")).ToBeVisibleAsync();

        // When
        await Page.ReloadAsync();
        await Expect(Page.GetByText("下書きを復元しました。")).ToBeVisibleAsync();
        await Expect(Page.GetByLabel("氏名")).ToHaveValueAsync("山田 太郎");
        await ClickAsync("次へ");
        await Expect(Page.GetByText("user@example.com")).ToBeVisibleAsync();
        await Expect(Page.GetByText("(未入力)")).ToBeVisibleAsync();
        await ClickAsync("登録");

        // Then
        await Expect(Page.GetByText("登録しました。")).ToBeVisibleAsync();
        Assert.Null(await Page.EvaluateAsync<string?>("() => localStorage.getItem('wizard.draft')"));
    }

    private Task ClickAsync(string name) =>
        Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true }).ClickAsync();
}
