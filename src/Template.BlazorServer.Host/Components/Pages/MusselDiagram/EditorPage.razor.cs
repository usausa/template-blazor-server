namespace Template.BlazorServer.Host.Components.Pages.MusselDiagram;

using global::MusselDiagram;

public sealed partial class EditorPage
{
    private readonly Diagram diagram = EditorSample.Create();

#pragma warning disable CA2213
    private MusselDiagramView? view;
#pragma warning restore CA2213

    private string? result;

    //--------------------------------------------------------------------------------
    // Initialize
    //--------------------------------------------------------------------------------

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || (view is null))
        {
            return Task.CompletedTask;
        }

        StateHasChanged();
        return view.ZoomToFitAsync();
    }

    //--------------------------------------------------------------------------------
    // Event
    //--------------------------------------------------------------------------------

    private static void OnMoving(DiagramMovingEventArgs e)
    {
        if (e.ElementIds.Contains(EditorSample.PinId))
        {
            e.Cancel = true;
            e.Reason = "The pin can't be moved in this sample.";
        }
    }

    private void OnSelectionChanged(IReadOnlyList<string> ids) =>
        result = ids.Count == 0 ? null : $"Selected: {String.Join(", ", ids)}";

    private void OnConnected(DiagramConnectedEventArgs e) =>
        result = $"Connected: {e.Source.ElementId} → {e.Target.ElementId}";

    //--------------------------------------------------------------------------------
    // Action
    //--------------------------------------------------------------------------------

    private Task ExecuteAsync(string command) => view?.Commands.ExecuteAsync(command) ?? Task.CompletedTask;

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static string? NoteOf(DiagramTemplateContext item) =>
        item.Texts.GetValueOrDefault("note") is { Length: > 0 } note ? note : null;

    private static string Note(DiagramTemplateContext item) => NoteOf(item) ?? "Note";

    private static string NoteClass(DiagramTemplateContext item) =>
        NoteOf(item) is null ? "sample-diagram-card-note sample-diagram-card-empty" : "sample-diagram-card-note";
}
