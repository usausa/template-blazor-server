namespace Template.BlazorServer.Host.Components.Pages.MusselDiagram;

using global::MusselDiagram;

public sealed partial class WorkflowPage
{
    private static readonly string[] Methods = ["GET", "POST", "PUT", "DELETE"];

    private readonly Diagram diagram = WorkflowSample.Create();

#pragma warning disable CA2213
    private MusselDiagramView? view;
#pragma warning restore CA2213

    private IReadOnlyList<DiagramIssue> issues = [];

    private IReadOnlyList<string> selection = [];

    //--------------------------------------------------------------------------------
    // Property
    //--------------------------------------------------------------------------------

    private DiagramNode? Selected => (selection.Count == 1) && (diagram.Find(selection[0]) is DiagramNode node) ? node : null;

    private string IssuesText => issues.Count == 0 ? "No issues" : $"Issues: {String.Join(" / ", issues.Select(static x => x.Message))}";

    //--------------------------------------------------------------------------------
    // Initialize
    //--------------------------------------------------------------------------------

    protected override void OnInitialized()
    {
        issues = diagram.Validate();
        diagram.Changed += OnDiagramChanged;
    }

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || (view is null))
        {
            return Task.CompletedTask;
        }

        StateHasChanged();
        return view.ZoomToFitAsync();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            diagram.Changed -= OnDiagramChanged;
        }

        base.Dispose(disposing);
    }

    //--------------------------------------------------------------------------------
    // Event
    //--------------------------------------------------------------------------------

    private void OnDiagramChanged(object? sender, DiagramChangedEventArgs e)
    {
        issues = diagram.Validate();
        _ = InvokeAsync(StateHasChanged);
    }

    private void OnSelectionChanged(IReadOnlyList<string> ids) => selection = ids;

    //--------------------------------------------------------------------------------
    // Action
    //--------------------------------------------------------------------------------

    private void Rename(DiagramNode node, string? name) =>
        diagram.Replace(node with { Label = String.IsNullOrWhiteSpace(name) ? null : name });

    private void Update(DiagramNode node, object data) => diagram.Replace(node with { Data = data });
}
