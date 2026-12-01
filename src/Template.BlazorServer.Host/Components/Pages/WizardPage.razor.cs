namespace Template.BlazorServer.Host.Components.Pages;

using System.Security.Cryptography;

using FluentValidation;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

using MudBlazor;

public sealed partial class WizardPage
{
    private const string DraftKey = "wizard.draft";

    private const int AccountStep = 0;

    private const int ProfileStep = 1;

    private const int ConfirmStep = 2;

    private const int UserNameLength = 20;

    private const int NameLength = 50;

    private static readonly RegistrationFormValidator Validator = new();

#pragma warning disable CA2213
    private MudForm form = default!;

    private MudStepper stepper = default!;
#pragma warning restore CA2213

    private RegistrationForm model = new();

    private int activeIndex;

    private bool accountCompleted;

    private bool profileCompleted;

    //--------------------------------------------------------------------------------
    // Property
    //--------------------------------------------------------------------------------

    [Inject]
    public required ProtectedLocalStorage LocalStorage { get; set; }

    [Inject]
    public required ISnackbar Snackbar { get; set; }

    //--------------------------------------------------------------------------------
    // Initialize
    //--------------------------------------------------------------------------------

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        var draft = await LoadDraftAsync();
        if (draft is null)
        {
            return;
        }

        model = draft.Form;
        accountCompleted = draft.Step > AccountStep;
        profileCompleted = draft.Step > ProfileStep;
        activeIndex = draft.Step;
        Snackbar.AddInfo("下書きを復元しました。");
        StateHasChanged();
    }

    //--------------------------------------------------------------------------------
    // Event
    //--------------------------------------------------------------------------------

    private async Task OnPreviewInteractionAsync(StepperInteractionEventArgs e)
    {
        if (e.Action == StepAction.Activate)
        {
            e.Cancel = (e.StepIndex > activeIndex) || stepper.IsCompleted;
            return;
        }

        if (e.Action != StepAction.Complete)
        {
            return;
        }

        await form.ValidateAsync();
        if (!form.IsValid)
        {
            e.Cancel = true;
            return;
        }

        if (e.StepIndex == ConfirmStep)
        {
            await LocalStorage.DeleteAsync(DraftKey);
        }
    }

    //--------------------------------------------------------------------------------
    // Action
    //--------------------------------------------------------------------------------

    private Task SaveDraftAsync() =>
        RunAsync(async () =>
        {
            await LocalStorage.SetAsync(DraftKey, new RegistrationDraft(activeIndex, model));
            Snackbar.AddSuccess("下書きを保存しました。");
        });

    private Task RegisterAsync() => RunAsync(stepper.NextStepAsync);

    private Task RestartAsync()
    {
        model = new RegistrationForm();
        return stepper.ResetAsync();
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private async Task<RegistrationDraft?> LoadDraftAsync()
    {
        try
        {
            var result = await LocalStorage.GetAsync<RegistrationDraft>(DraftKey);
            return result.Success ? result.Value : null;
        }
        catch (CryptographicException)
        {
            await LocalStorage.DeleteAsync(DraftKey);
            return null;
        }
    }

    //--------------------------------------------------------------------------------
    // Form
    //--------------------------------------------------------------------------------

    internal sealed class RegistrationForm
    {
        public string Email { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Company { get; set; } = string.Empty;
    }

    private sealed record RegistrationDraft(int Step, RegistrationForm Form);

    internal sealed class RegistrationFormValidator : AbstractValidator<RegistrationForm>
    {
        public RegistrationFormValidator()
        {
            RuleFor(static x => x.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("メールアドレスを入力してください。")
                .EmailAddress().WithMessage("メールアドレスの形式で入力してください。");
            RuleFor(static x => x.UserName)
                .NotEmpty().WithMessage("ユーザー名を入力してください。")
                .MaximumLength(UserNameLength).WithMessage($"ユーザー名は{UserNameLength}文字以内で入力してください。");
            RuleFor(static x => x.FullName)
                .NotEmpty().WithMessage("氏名を入力してください。")
                .MaximumLength(NameLength).WithMessage($"氏名は{NameLength}文字以内で入力してください。");
            RuleFor(static x => x.Company)
                .MaximumLength(NameLength).WithMessage($"会社名は{NameLength}文字以内で入力してください。");
        }

        public Func<object, string, Task<IEnumerable<string>>> ValidateValue => async (model, propertyName) =>
        {
            var result = await ValidateAsync(ValidationContext<RegistrationForm>.CreateWithOptions((RegistrationForm)model, x => x.IncludeProperties(propertyName)));
            return result.IsValid ? [] : result.Errors.Select(static e => e.ErrorMessage);
        };
    }
}
