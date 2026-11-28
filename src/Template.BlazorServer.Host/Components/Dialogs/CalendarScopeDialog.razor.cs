namespace Template.BlazorServer.Host.Components.Dialogs;

using Microsoft.AspNetCore.Components;

using MudBlazor;

public sealed partial class CalendarScopeDialog
{
    private CalendarEditScope scope;

    //--------------------------------------------------------------------------------
    // Parameter
    //--------------------------------------------------------------------------------

    [Parameter]
    public required string Title { get; set; }

    [Parameter]
    public bool AllowThis { get; set; }

    [CascadingParameter]
    public required IMudDialogInstance MudDialog { get; set; }

    //--------------------------------------------------------------------------------
    // Events
    //--------------------------------------------------------------------------------

    protected override void OnInitialized()
    {
        scope = AllowThis ? CalendarEditScope.This : CalendarEditScope.Following;
    }

    private void OnOkClick() => MudDialog.Close(DialogResult.Ok(scope));

    private void OnCancelClick() => MudDialog.Cancel();
}
