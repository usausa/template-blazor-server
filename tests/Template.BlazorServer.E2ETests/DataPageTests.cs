namespace Template.BlazorServer;

using Microsoft.Playwright;

public sealed class DataPageTests : E2ETestBase
{
    [Fact]
    public async Task ChangeIsShownOnOtherPage()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        var other = await Context.NewPageAsync();
        await other.GotoAsync(factory.ServerAddress + "/data");
        await Page.GotoAsync(factory.ServerAddress + "/data");

        // When
        await AddAsync(Page, "E2E Item", "10");

        // Then
        await Expect(FindRow(other, "E2E Item")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task StaleEditShowsVersionMismatch()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        var other = await Context.NewPageAsync();
        await other.GotoAsync(factory.ServerAddress + "/data");
        await Page.GotoAsync(factory.ServerAddress + "/data");
        await AddAsync(Page, "E2E Edit", "1");
        await Expect(FindRow(other, "E2E Edit")).ToBeVisibleAsync();
        await FindRow(other, "E2E Edit").Locator("button").First.ClickAsync();

        await FindRow(Page, "E2E Edit").Locator("button").First.ClickAsync();
        await Page.Locator(".mud-dialog").GetByLabel("値").FillAsync("2");
        await Page.Locator(".mud-dialog").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();
        await Expect(Page.GetByText("更新しました。")).ToBeVisibleAsync();

        // When
        await other.Locator(".mud-dialog").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(other.GetByText("ほかで更新されています。")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DoubleClickOpensOneDialog()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await Page.GotoAsync(factory.ServerAddress + "/data");

        // When
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "追加" }).DblClickAsync();
        var dialog = Page.Locator(".mud-dialog");
        await dialog.First.GetByLabel("名前").FillAsync("E2E Double");
        await dialog.First.GetByLabel("値").FillAsync("1");
        await dialog.First.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();
        await Expect(Page.GetByText("追加しました。")).ToBeVisibleAsync();

        // Then
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(FindRow(Page, "E2E Double")).ToHaveCountAsync(1);
    }

    private static ILocator FindRow(IPage page, string name) =>
        page.Locator("tr", new PageLocatorOptions { HasText = name });

    private async Task AddAsync(IPage page, string name, string value)
    {
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "追加" }).ClickAsync();
        var dialog = page.Locator(".mud-dialog");
        await dialog.GetByLabel("名前").FillAsync(name);
        await dialog.GetByLabel("値").FillAsync(value);
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();
        await Expect(page.GetByText("追加しました。")).ToBeVisibleAsync();
    }
}
