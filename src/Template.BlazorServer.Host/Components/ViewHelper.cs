namespace Template.BlazorServer.Host.Components;

public static class ViewHelper
{
    private static readonly Dictionary<string, string> CalendarColorNames = new(StringComparer.Ordinal)
    {
        [CalendarColors.Blue] = "青",
        [CalendarColors.Green] = "緑",
        [CalendarColors.Red] = "赤",
        [CalendarColors.Orange] = "橙",
        [CalendarColors.Yellow] = "黄",
        [CalendarColors.Purple] = "紫"
    };

    //--------------------------------------------------------------------------------
    // Calendar
    //--------------------------------------------------------------------------------

    public static string CalendarColorName(string color) => CalendarColorNames.GetValueOrDefault(color, color);
}
