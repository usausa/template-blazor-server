namespace Template.BlazorServer.Host.Components.Pages.Smart;

using global::Smart.AspNetCore.Components;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

using MudBlazor;

using Template.BlazorServer.Host.Components.Shared;

public sealed partial class UnsavedChangesPage
{
    private readonly FormModel model = new();

    private EditContext editContext = default!;

    private string? result;

    //--------------------------------------------------------------------------------
    // Property
    //--------------------------------------------------------------------------------

    [Inject]
    public required IDialogService DialogService { get; set; }

    private string StateText => editContext.IsModified() ? "Modified" : "Not modified";

    //--------------------------------------------------------------------------------
    // Initialize
    //--------------------------------------------------------------------------------

    protected override void OnInitialized() =>
        editContext = new EditContext(model);

    //--------------------------------------------------------------------------------
    // Event
    //--------------------------------------------------------------------------------

    private void Save()
    {
        editContext.NotifyUnmodified();
        result = "Saved";
    }

    private async Task<bool> ConfirmLeaveAsync()
    {
        if (await DialogService.ShowConfirm("Unsaved changes", "Leave this page without saving?", "Leave", "Stay"))
        {
            return true;
        }

        result = "Stayed on this page";
        await InvokeAsync(StateHasChanged);
        return false;
    }

    //--------------------------------------------------------------------------------
    // Model
    //--------------------------------------------------------------------------------

    private sealed class FormModel
    {
        public string? Name { get; set; }

        public string? Memo { get; set; }
    }
}
