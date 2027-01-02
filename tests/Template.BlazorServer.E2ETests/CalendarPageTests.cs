namespace Template.BlazorServer;

using System.Globalization;
using System.Text.RegularExpressions;

using Microsoft.Playwright;

using Template.BlazorServer.Infrastructure.Holidays;

public sealed class CalendarPageTests : E2ETestBase
{
    private const int HourHeight = 48;

    [Fact]
    public async Task QuickCreateIsShownOnOtherPage()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        var other = await Context.NewPageAsync();
        await OpenAsync(other, factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);

        // When
        await CreateAsync(Page, 3, 10, "E2E 会議");

        // Then
        await Expect(FindEvent(other, "E2E 会議")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task EventCanBeMovedEditedAndDeleted()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        await CreateAsync(Page, 1, 9, "E2E 移動");

        // When
        var target = Page.Locator(".mc-column").Nth(2);
        var date = await target.GetAttributeAsync("data-date");
        var box = (await FindEvent(Page, "E2E 移動").BoundingBoxAsync())!;
        var column = (await target.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 10);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 20, new MouseMoveOptions { Steps = 3 });
        await Page.Mouse.MoveAsync(column.X + (column.Width / 2), box.Y + 10 + HourHeight, new MouseMoveOptions { Steps = 12 });
        await Page.Mouse.UpAsync();

        // Then
        await Expect(Page.Locator($".mc-event[data-start='{date}T10:00:00']")).ToHaveCountAsync(1);

        // When
        await FindEvent(Page, "E2E 移動").ClickAsync();
        await Page.Locator(".calendar-popup").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "編集" }).ClickAsync();
        var dialog = Page.Locator(".mud-dialog");
        await dialog.GetByLabel("タイトル").FillAsync("E2E 変更後");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("更新しました。")).ToBeVisibleAsync();
        await Expect(FindEvent(Page, "E2E 変更後")).ToBeVisibleAsync();

        // When
        await FindEvent(Page, "E2E 変更後").ClickAsync();
        await Page.Locator(".calendar-popup").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "削除" }).ClickAsync();
        await Page.Locator(".mud-dialog").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("削除しました。")).ToBeVisibleAsync();
        await Expect(FindEvent(Page, "E2E 変更後")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task EventColorIsChosenAndKeptAfterMove()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        await CreateAsync(Page, 1, 13, "E2E 色");
        var dialog = Page.Locator(".mud-dialog");
        var red = new Regex("--mc-color: #E02F44");

        // When
        await FindEvent(Page, "E2E 色").ClickAsync();
        await Page.Locator(".calendar-popup").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "編集" }).ClickAsync();
        await dialog.GetByLabel("色", new LocatorGetByLabelOptions { Exact = true }).ClickAsync();
        await Page.Locator(".mud-popover-open .mud-list-item", new PageLocatorOptions { HasText = "赤" }).ClickAsync();
        await Expect(dialog.GetByLabel("色", new LocatorGetByLabelOptions { Exact = true })).ToHaveValueAsync("赤");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("更新しました。")).ToBeVisibleAsync();
        await Expect(FindEvent(Page, "E2E 色")).ToHaveAttributeAsync("style", red);

        // When
        var target = Page.Locator(".mc-column").Nth(2);
        var date = await target.GetAttributeAsync("data-date");
        var box = (await FindEvent(Page, "E2E 色").BoundingBoxAsync())!;
        var column = (await target.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 10);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 20, new MouseMoveOptions { Steps = 3 });
        await Page.Mouse.MoveAsync(column.X + (column.Width / 2), box.Y + 10, new MouseMoveOptions { Steps = 12 });
        await Page.Mouse.UpAsync();

        // Then
        await Expect(Page.Locator($".mc-event[data-start='{date}T13:00:00']")).ToHaveCountAsync(1);
        await Expect(FindEvent(Page, "E2E 色")).ToHaveAttributeAsync("style", red);

        // When
        await FindEvent(Page, "E2E 色").ClickAsync();

        // Then
        await Expect(Page.Locator(".calendar-popup .calendar-swatch")).ToHaveAttributeAsync("style", "--calendar-color: #E02F44");
    }

    [Fact]
    public async Task WeeklyEventIsMovedOnceAndDeletedOnward()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var monday = DateOnly.Parse((await Page.Locator(".mc-column").Nth(1).GetAttributeAsync("data-date"))!, CultureInfo.InvariantCulture);
        await CreateAsync(Page, 1, 9, "E2E 毎週");
        var dialog = Page.Locator(".mud-dialog");

        // When
        await FindEvent(Page, "E2E 毎週").ClickAsync();
        await Page.Locator(".calendar-popup").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "編集" }).ClickAsync();
        await dialog.GetByLabel("繰り返し", new LocatorGetByLabelOptions { Exact = true }).ClickAsync();
        await Page.Locator(".mud-popover-open .mud-list-item", new PageLocatorOptions { HasText = "毎週 月曜日" }).ClickAsync();
        await Expect(dialog.GetByLabel("繰り返し", new LocatorGetByLabelOptions { Exact = true })).ToHaveValueAsync("毎週 月曜日");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();
        await Expect(Page.GetByText("更新しました。")).ToBeVisibleAsync();
        await MoveWeekAsync("j", monday.AddDays(7));

        // Then
        await Expect(Page.Locator(EventAt(monday.AddDays(7), 9))).ToHaveCountAsync(1);

        // When
        var box = (await FindEvent(Page, "E2E 毎週").BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 10);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 20, new MouseMoveOptions { Steps = 3 });
        await Page.Mouse.MoveAsync(box.X + (box.Width / 2), box.Y + 10 + HourHeight, new MouseMoveOptions { Steps = 12 });
        await Page.Mouse.UpAsync();
        await Expect(dialog.GetByText("繰り返しの予定の変更")).ToBeVisibleAsync();
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.Locator(EventAt(monday.AddDays(7), 10))).ToHaveCountAsync(1);
        await MoveWeekAsync("k", monday);
        await Expect(Page.Locator(EventAt(monday, 9))).ToHaveCountAsync(1);

        // When
        await MoveWeekAsync("j", monday.AddDays(7));
        await MoveWeekAsync("j", monday.AddDays(14));
        await FindEvent(Page, "E2E 毎週").ClickAsync();
        await Expect(Page.Locator(".calendar-popup")).ToContainTextAsync("毎週 月曜日");
        await Page.Locator(".calendar-popup").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "削除" }).ClickAsync();
        await dialog.GetByText("これ以降のすべての予定").ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("削除しました。")).ToBeVisibleAsync();
        await Expect(FindEvent(Page, "E2E 毎週")).ToHaveCountAsync(0);
        await MoveWeekAsync("j", monday.AddDays(21));
        await Expect(FindEvent(Page, "E2E 毎週")).ToHaveCountAsync(0);
        await MoveWeekAsync("k", monday.AddDays(14));
        await MoveWeekAsync("k", monday.AddDays(7));
        await Expect(Page.Locator(EventAt(monday.AddDays(7), 10))).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task YearAndScheduleViewsAreShown()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var dialog = Page.Locator(".mud-dialog");

        // When
        await Page.Keyboard.PressAsync("a");

        // Then
        await Expect(Page.Locator(".mc-schedule")).ToContainTextAsync("予定はありません");

        // When
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "作成", Exact = true }).ClickAsync();
        await dialog.GetByLabel("タイトル", new LocatorGetByLabelOptions { Exact = true }).FillAsync("E2E スケジュール");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("予定を作成しました。")).ToBeVisibleAsync();
        await Expect(Page.Locator(".mc-schedule")).ToContainTextAsync("E2E スケジュール");

        // When
        await Page.Keyboard.PressAsync("y");

        // Then
        await Expect(Page.Locator(".mc-year")).ToBeVisibleAsync();
        await Expect(Page.Locator(".calendar-title")).ToHaveTextAsync(new Regex("^\\d{4}年$"));

        // When
        await Page.Locator(".mc-year [aria-current='date']").First.ClickAsync();

        // Then
        await Expect(Page.Locator(".mc-column")).ToHaveCountAsync(1);
    }

    [Fact]
    public async Task EventInOtherTimeZoneShowsBothTimes()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var monday = DateOnly.Parse((await Page.Locator(".mc-column").Nth(1).GetAttributeAsync("data-date"))!, CultureInfo.InvariantCulture);
        await CreateAsync(Page, 1, 9, "E2E ゾーン");
        var dialog = Page.Locator(".mud-dialog");
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");
        var expected = TimeZoneInfo.ConvertTimeFromUtc(TimeZoneInfo.ConvertTimeToUtc(monday.ToDateTime(new TimeOnly(9, 0)), newYork), tokyo);

        // When
        await FindEvent(Page, "E2E ゾーン").ClickAsync();
        await Page.Locator(".calendar-popup").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "編集" }).ClickAsync();
        var zone = dialog.GetByLabel("タイムゾーン", new LocatorGetByLabelOptions { Exact = true });
        await zone.ClickAsync();
        await zone.FillAsync("New_York");
        await Page.Locator(".mud-popover-open .mud-list-item", new PageLocatorOptions { HasText = "America/New_York" }).ClickAsync();
        await Expect(zone).ToHaveValueAsync(new Regex("America/New_York"));
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("更新しました。")).ToBeVisibleAsync();
        await Expect(Page.Locator(String.Create(CultureInfo.InvariantCulture, $".mc-event[data-start='{expected:yyyy-MM-ddTHH:mm:ss}']"))).ToHaveCountAsync(1);

        // When
        await FindEvent(Page, "E2E ゾーン").ClickAsync();

        // Then
        await Expect(Page.Locator(".calendar-popup")).ToContainTextAsync("9:00 – 10:00 (America/New_York)");
    }

    [Fact]
    public async Task DisplaySettingIsRemembered()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var dialog = Page.Locator(".mud-dialog");

        // When
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "タイムゾーン: Asia/Tokyo" }).ClickAsync();
        var second = dialog.GetByLabel("2 つ目のタイムゾーン", new LocatorGetByLabelOptions { Exact = true });
        await second.ClickAsync();
        await second.FillAsync("New_York");
        await Page.Locator(".mud-popover-open .mud-list-item", new PageLocatorOptions { HasText = "America/New_York" }).ClickAsync();
        await Expect(second).ToHaveValueAsync(new Regex("America/New_York"));
        await dialog.GetByLabel("2 つ目の名前", new LocatorGetByLabelOptions { Exact = true }).FillAsync("NY");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.Locator(".mc-zones")).ToContainTextAsync("NY");
        await Expect(Page.Locator(".mc-zones")).ToContainTextAsync("UTC+9");

        // When
        await Page.ReloadAsync();

        // Then
        await Expect(Page.Locator(".mc-zones")).ToContainTextAsync("NY");
        await Expect(Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "タイムゾーン: Asia/Tokyo" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task FirstDayOfWeekIsChangedAndRemembered()
    {
        // Given
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Asia/Tokyo"));
        var sunday = today.AddDays(-(int)today.DayOfWeek).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7)).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var dialog = Page.Locator(".mud-dialog");

        // Then
        await Expect(Page.Locator(".mc-column").First).ToHaveAttributeAsync("data-date", sunday);
        await Expect(Page.Locator(".mussel-mini-month .mm-weekday").First).ToHaveTextAsync("日");

        // When
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "表示の設定" }).ClickAsync();
        await dialog.GetByLabel("週の始まり", new LocatorGetByLabelOptions { Exact = true }).ClickAsync();
        await Page.Locator(".mud-popover-open .mud-list-item", new PageLocatorOptions { HasText = "月曜日" }).ClickAsync();
        await Expect(dialog.GetByLabel("週の始まり", new LocatorGetByLabelOptions { Exact = true })).ToHaveValueAsync("月曜日");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.Locator(".mc-column").First).ToHaveAttributeAsync("data-date", monday);
        await Expect(Page.Locator(".mussel-mini-month .mm-weekday").First).ToHaveTextAsync("月");

        // When
        await Page.ReloadAsync();

        // Then
        await Expect(Page.Locator(".mc-column").First).ToHaveAttributeAsync("data-date", monday);

        // When
        await Page.Keyboard.PressAsync("c");
        await dialog.GetByLabel("繰り返し", new LocatorGetByLabelOptions { Exact = true }).ClickAsync();
        await Page.Locator(".mud-popover-open .mud-list-item", new PageLocatorOptions { HasText = "カスタム…" }).ClickAsync();

        // Then
        await Expect(Page.Locator(".mud-dialog .mud-toggle-item").First).ToHaveTextAsync("月");
    }

    [Fact]
    public async Task ViewAndHiddenCalendarAreRemembered()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        await CreateAsync(Page, 3, 11, "E2E 隠す");

        // When
        await Page.Keyboard.PressAsync("m");
        await Expect(Page.Locator(".mc-month")).ToBeVisibleAsync();
        await FindCalendar(Page, "仕事").UncheckAsync();
        await Expect(Page.Locator(".mc-bar", new PageLocatorOptions { HasText = "E2E 隠す" })).ToHaveCountAsync(0);
        await Page.ReloadAsync();

        // Then
        await Expect(Page.Locator(".mc-month")).ToBeVisibleAsync();
        await Expect(FindCalendar(Page, "仕事")).Not.ToBeCheckedAsync();
        await Expect(Page.Locator(".mc-bar", new PageLocatorOptions { HasText = "E2E 隠す" })).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task HolidayCalendarIsShownAndHidden()
    {
        // Given
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Asia/Tokyo"));
        var sunday = today.AddDays(-(int)today.DayOfWeek);
        var day = sunday == today ? sunday.AddDays(1) : sunday;
        var text = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        await using var factory = new E2EApplicationFactory { Holidays = [new Holiday(day, "E2E 祝日")] };
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var bar = Page.Locator(".mc-allday .mc-bar", new PageLocatorOptions { HasText = "E2E 祝日" });
        var mini = Page.Locator($".mussel-mini-month td[data-date='{text}']");
        var popup = Page.Locator(".calendar-popup");

        // Then
        await Expect(FindCalendar(Page, "日本の祝日")).ToBeCheckedAsync();
        await Expect(bar).ToHaveAttributeAsync("data-first", text);
        await Expect(bar).ToHaveAttributeAsync("data-read-only", "true");
        await Expect(mini).ToHaveAttributeAsync("title", "E2E 祝日");

        // When
        await bar.ClickAsync();

        // Then
        await Expect(popup).ToContainTextAsync("E2E 祝日");
        await Expect(popup.GetByRole(AriaRole.Button)).ToHaveTextAsync(["閉じる"]);

        // When
        await popup.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "閉じる" }).ClickAsync();
        await FindCalendar(Page, "日本の祝日").UncheckAsync();

        // Then
        await Expect(bar).ToHaveCountAsync(0);
        await Expect(mini).Not.ToHaveAttributeAsync("title", "E2E 祝日");

        // When
        await Page.ReloadAsync();

        // Then
        await Expect(Page.Locator(".mc-column").First).ToBeVisibleAsync();
        await Expect(FindCalendar(Page, "日本の祝日")).Not.ToBeCheckedAsync();
        await Expect(bar).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task CalendarCanBeAddedEditedAndDeleted()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var dialog = Page.Locator(".mud-dialog");

        // When
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "カレンダーを追加" }).ClickAsync();
        await dialog.GetByLabel("名前").FillAsync("E2E 予定表");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "紫" }).ClickAsync();
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("追加しました。")).ToBeVisibleAsync();
        await Expect(FindCalendar(Page, "E2E 予定表")).ToBeCheckedAsync();
        await Expect(FindCalendar(Page, "E2E 予定表")).ToHaveAttributeAsync("style", "accent-color: #A352CC");

        // When
        await OpenCalendarMenuAsync("E2E 予定表", "編集");
        await dialog.GetByLabel("名前").FillAsync("E2E 変更");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("更新しました。")).ToBeVisibleAsync();
        await Expect(FindCalendar(Page, "E2E 変更")).ToBeVisibleAsync();

        // When
        await OpenCalendarMenuAsync("E2E 変更", "削除");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("削除しました。")).ToBeVisibleAsync();
        await Expect(FindCalendar(Page, "E2E 変更")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ShortcutsAndAllDayDialogWork()
    {
        // Given
        await using var factory = new E2EApplicationFactory();
        factory.UseKestrel(0);
        factory.StartServer();

        await LoginAsync(factory.ServerAddress);
        await OpenAsync(Page, factory.ServerAddress);
        var dialog = Page.Locator(".mud-dialog");

        // When
        await Page.Keyboard.PressAsync("c");

        // Then
        await Expect(dialog.GetByText("予定の作成")).ToBeVisibleAsync();

        // When
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "CANCEL" }).ClickAsync();
        var column = Page.Locator(".mc-column").Nth(3);
        var date = await column.GetAttributeAsync("data-date");
        var box = (await column.BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(box.X + (box.Width / 2), box.Y + (10 * HourHeight) + 10);
        await Page.GetByLabel("タイトルを追加").FillAsync("E2E 終日");
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "その他の設定" }).ClickAsync();
        await dialog.GetByLabel("終日").CheckAsync();
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "OK" }).ClickAsync();

        // Then
        await Expect(Page.GetByText("予定を作成しました。")).ToBeVisibleAsync();
        await Expect(Page.Locator(".mc-allday .mc-bar", new PageLocatorOptions { HasText = "E2E 終日" })).ToHaveAttributeAsync("data-first", date!);

        // When
        await Page.Keyboard.PressAsync("d");
        await Expect(Page.Locator(".mc-column")).ToHaveCountAsync(1);
        var today = DateOnly.Parse((await Page.Locator(".mc-column").GetAttributeAsync("data-date"))!, CultureInfo.InvariantCulture);
        await Page.Keyboard.PressAsync("j");
        await Expect(Page.Locator(".mc-column")).ToHaveAttributeAsync("data-date", today.AddDays(1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await Page.Keyboard.PressAsync("t");
        await Expect(Page.Locator(".mc-column")).ToHaveAttributeAsync("data-date", today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        await Page.Keyboard.PressAsync("x");

        // Then
        await Expect(Page.Locator(".mc-column")).ToHaveCountAsync(4);
    }

    private static ILocator FindEvent(IPage page, string title) =>
        page.Locator(".mc-event", new PageLocatorOptions { HasText = title });

    private static ILocator FindCalendar(IPage page, string name) =>
        page.GetByRole(AriaRole.Checkbox, new PageGetByRoleOptions { Name = name, Exact = true });

    private static string EventAt(DateOnly date, int hour) =>
        String.Create(CultureInfo.InvariantCulture, $".mc-event[data-start='{date:yyyy-MM-dd}T{hour:00}:00:00']");

    private async Task MoveWeekAsync(string key, DateOnly monday)
    {
        await Page.Keyboard.PressAsync(key);
        await Expect(Page.Locator(".mc-column").Nth(1)).ToHaveAttributeAsync("data-date", monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    }

    private async Task OpenCalendarMenuAsync(string name, string action)
    {
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = $"{name} の操作", Exact = true }).ClickAsync();
        await Page.Locator(".mud-popover-open .mud-menu-item", new PageLocatorOptions { HasText = action }).ClickAsync();
    }

    private async Task OpenAsync(IPage page, string serverAddress)
    {
        await page.GotoAsync(serverAddress + "/calendar");
        await Expect(page.Locator(".mc-column").First).ToBeVisibleAsync();
    }

    private async Task CreateAsync(IPage page, int column, int hour, string title)
    {
        var box = (await page.Locator(".mc-column").Nth(column).BoundingBoxAsync())!;
        await page.Mouse.ClickAsync(box.X + (box.Width / 2), box.Y + (hour * HourHeight) + 10);
        var field = page.GetByLabel("タイトルを追加");
        await field.FillAsync(title);
        await field.PressAsync("Enter");
        await Expect(page.GetByText("予定を作成しました。")).ToBeVisibleAsync();
        await Expect(FindEvent(page, title)).ToBeVisibleAsync();
    }
}
