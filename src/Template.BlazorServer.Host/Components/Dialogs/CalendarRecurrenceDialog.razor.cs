namespace Template.BlazorServer.Host.Components.Dialogs;

using FluentValidation;

using Microsoft.AspNetCore.Components;

using MudBlazor;

public sealed partial class CalendarRecurrenceDialog
{
    private const string DayMode = "day";

    private const string OrdinalMode = "ordinal";

    private const string LastMode = "last";

    private const string NoEnd = "none";

    private const string DateEnd = "date";

    private const string CountEnd = "count";

    private const int DefaultCount = 10;

    private static readonly TimeOnly EndOfDay = new(23, 59, 59);

    private static readonly RecurrenceFormValidator Validator = new();

#pragma warning disable CA2213
    private MudForm form = default!;
#pragma warning restore CA2213

    private RecurrenceForm model = default!;

    private bool daysMissing;

    //--------------------------------------------------------------------------------
    // Parameter
    //--------------------------------------------------------------------------------

    [Parameter]
    public CalendarRecurrence? Recurrence { get; set; }

    [Parameter]
    public required DateOnly Start { get; set; }

    [Parameter]
    public required bool AllDay { get; set; }

    [Parameter]
    public required TimeZoneInfo Zone { get; set; }

    [Parameter]
    public required DayOfWeek FirstDayOfWeek { get; set; }

    [CascadingParameter]
    public required IMudDialogInstance MudDialog { get; set; }

    private IReadOnlyList<DayOfWeek> Week => ViewHelper.CalendarWeek(FirstDayOfWeek);

    private bool OrdinalAvailable => CalendarRecurrence.OrdinalOf(Start) <= 4;

    private bool LastAvailable => CalendarRecurrence.IsLastWeek(Start);

    //--------------------------------------------------------------------------------
    // Events
    //--------------------------------------------------------------------------------

    protected override void OnInitialized()
    {
        var recurrence = Recurrence ?? new CalendarRecurrence { Frequency = CalendarFrequency.Weekly, Days = [Start.DayOfWeek] };
        var until = recurrence.UntilDate ?? (recurrence.UntilAt is { } at ? DateOnly.FromDateTime(CalendarTime.ToLocal(at, false, Zone)) : null);
        model = new RecurrenceForm
        {
            Start = Start,
            Interval = recurrence.Interval,
            Frequency = recurrence.Frequency,
            Days = recurrence.Frequency == CalendarFrequency.Weekly ? [.. recurrence.Days] : [Start.DayOfWeek],
            MonthlyMode = MonthlyModeOf(recurrence),
            EndMode = recurrence.Count.HasValue ? CountEnd : until.HasValue ? DateEnd : NoEnd,
            UntilDate = (until ?? Start.AddMonths(1)).ToDateTime(TimeOnly.MinValue),
            Count = recurrence.Count ?? DefaultCount
        };
    }

    private async Task OnOkClick()
    {
        await form.ValidateAsync();
        daysMissing = (model.Frequency == CalendarFrequency.Weekly) && !model.Days.Any();
        if (!form.IsValid || daysMissing)
        {
            return;
        }

        var ordinal = model.Frequency == CalendarFrequency.Monthly ? OrdinalOf(model.MonthlyMode) : 0;
        var until = model.EndMode == DateEnd ? DateOnly.FromDateTime(model.UntilDate!.Value) : (DateOnly?)null;
        MudDialog.Close(DialogResult.Ok(new CalendarRecurrence
        {
            Frequency = model.Frequency,
            Interval = model.Interval,
            Days = model.Frequency == CalendarFrequency.Weekly ? [.. model.Days] : ordinal != 0 ? [Start.DayOfWeek] : [],
            Ordinal = ordinal,
            Count = model.EndMode == CountEnd ? model.Count : null,
            UntilDate = AllDay ? until : null,
            UntilAt = !AllDay && (until is { } date) ? CalendarTime.ToUtc(date.ToDateTime(EndOfDay), Zone) : null
        }));
    }

    private void OnCancelClick() => MudDialog.Cancel();

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private string MonthlyModeOf(CalendarRecurrence recurrence)
    {
        if ((recurrence.Frequency != CalendarFrequency.Monthly) || (recurrence.Days.Count == 0))
        {
            return DayMode;
        }

        if (recurrence.Ordinal == -1)
        {
            return LastAvailable ? LastMode : OrdinalMode;
        }

        return OrdinalAvailable ? OrdinalMode : LastMode;
    }

    private int OrdinalOf(string mode) =>
        mode switch
        {
            LastMode => -1,
            OrdinalMode => CalendarRecurrence.OrdinalOf(Start),
            _ => 0
        };

    private string MonthlyText(string mode)
    {
        var ordinal = OrdinalOf(mode);
        var recurrence = new CalendarRecurrence { Frequency = CalendarFrequency.Monthly, Days = ordinal != 0 ? [Start.DayOfWeek] : [], Ordinal = ordinal };
        return ViewHelper.CalendarRecurrenceText(recurrence, Start, Zone, FirstDayOfWeek);
    }

    private static string UnitText(CalendarFrequency frequency) =>
        frequency switch
        {
            CalendarFrequency.Daily => "日",
            CalendarFrequency.Weekly => "週",
            CalendarFrequency.Monthly => "か月",
            _ => "年"
        };

    //--------------------------------------------------------------------------------
    // Form
    //--------------------------------------------------------------------------------

    internal sealed class RecurrenceForm
    {
        public DateOnly Start { get; set; }

        public int Interval { get; set; } = 1;

        public CalendarFrequency Frequency { get; set; }

        public IEnumerable<DayOfWeek> Days { get; set; } = [];

        public string MonthlyMode { get; set; } = DayMode;

        public string EndMode { get; set; } = NoEnd;

        public DateTime? UntilDate { get; set; }

        public int Count { get; set; } = DefaultCount;
    }

    internal sealed class RecurrenceFormValidator : AbstractValidator<RecurrenceForm>
    {
        public RecurrenceFormValidator()
        {
            RuleFor(static x => x.Interval)
                .InclusiveBetween(1, CalendarRecurrence.MaxInterval).WithMessage($"間隔は1〜{CalendarRecurrence.MaxInterval}で入力してください。");
            RuleFor(static x => x.UntilDate)
                .NotNull().WithMessage("終了日を入力してください。")
                .Must(static (form, value) => (value is null) || (DateOnly.FromDateTime(value.Value) >= form.Start)).WithMessage("終了日は開始日以降にしてください。")
                .When(static x => x.EndMode == DateEnd);
            RuleFor(static x => x.Count)
                .InclusiveBetween(1, CalendarRecurrence.MaxCount).WithMessage($"回数は1〜{CalendarRecurrence.MaxCount}で入力してください。")
                .When(static x => x.EndMode == CountEnd);
        }

        public Func<object, string, Task<IEnumerable<string>>> ValidateValue => async (model, propertyName) =>
        {
            var result = await ValidateAsync(ValidationContext<RecurrenceForm>.CreateWithOptions((RecurrenceForm)model, x => x.IncludeProperties(propertyName)));
            return result.IsValid ? [] : result.Errors.Select(static e => e.ErrorMessage);
        };
    }
}
