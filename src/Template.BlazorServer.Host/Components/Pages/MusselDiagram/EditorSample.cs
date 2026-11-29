namespace Template.BlazorServer.Host.Components.Pages.MusselDiagram;

using System.Collections.Immutable;

using global::MusselDiagram;

public static class EditorSample
{
    public const string PinId = "pin";

    private const string StarIcon = "<path d=\"M12 2.5l2.9 6 6.6.9-4.8 4.6 1.2 6.5L12 17.4l-5.9 3.1 1.2-6.5-4.8-4.6 6.6-.9z\" fill=\"#F59E0B\" />";

    private const string TriangleIcon = "<path d=\"M12 3l10 18H2z\" fill=\"#10B981\" />";

    private const string PinIcon = "<path d=\"M12 2a7 7 0 0 0-7 7c0 5.2 7 13 7 13s7-7.8 7-13a7 7 0 0 0-7-7z\" fill=\"#EF4444\" /><circle cx=\"12\" cy=\"9\" r=\"2.6\" fill=\"#FFFFFF\" />";

    private const string FrameIcon = "<rect x=\"3\" y=\"3\" width=\"8\" height=\"8\" rx=\"1\" fill=\"currentColor\" /><rect x=\"13\" y=\"3\" width=\"8\" height=\"8\" rx=\"1\" fill=\"currentColor\" /><rect x=\"3\" y=\"13\" width=\"8\" height=\"8\" rx=\"1\" fill=\"currentColor\" /><rect x=\"13\" y=\"13\" width=\"8\" height=\"8\" rx=\"1\" fill=\"currentColor\" />";

    private const string Hexagon = "M0.25,0L0.75,0L1,0.5L0.75,1L0.25,1L0,0.5Z";

    public static DiagramSchema Schema { get; } = new()
    {
        NodeTypes =
        [
            new DiagramNodeType
            {
                Name = "rectangle",
                DisplayName = "Rectangle",
                Category = "shape",
                Size = new DiagramSize(140, 60),
                Look = new DiagramLook { Fill = "#E3F2FD", Stroke = "#1E88E5" },
                Ports =
                [
                    new DiagramPortDefinition { Id = "in", Direction = DiagramPortDirection.In, Side = DiagramSide.Left },
                    new DiagramPortDefinition { Id = "out", Direction = DiagramPortDirection.Out, Side = DiagramSide.Right }
                ]
            },
            new DiagramNodeType
            {
                Name = "ellipse",
                DisplayName = "Ellipse",
                Category = "shape",
                Size = new DiagramSize(120, 60),
                Look = new DiagramLook { Shape = DiagramShape.Ellipse, Fill = "#F3E8FF", Stroke = "#9333EA" }
            },
            new DiagramNodeType
            {
                Name = "diamond",
                DisplayName = "Diamond",
                Category = "shape",
                Size = new DiagramSize(120, 80),
                Look = new DiagramLook { Shape = DiagramShape.Diamond, Fill = "#FFF3E0", Stroke = "#FB8C00" }
            },
            new DiagramNodeType
            {
                Name = "hexagon",
                DisplayName = "Hexagon",
                Category = "shape",
                Size = new DiagramSize(120, 80),
                Look = new DiagramLook { Shape = DiagramShape.Path, Path = Hexagon, Fill = "#E0F2F1", Stroke = "#00897B" }
            },
            new DiagramNodeType
            {
                Name = "card",
                DisplayName = "Card",
                Category = "shape",
                Size = new DiagramSize(160, 60),
                Look = new DiagramLook { Fill = "#F1F8E9", Stroke = "#7CB342" },
                Slots = [new DiagramLabelSlot { Name = "title" }, new DiagramLabelSlot { Name = "note", DefaultText = "Note" }],
                Ports =
                [
                    new DiagramPortDefinition { Id = "in", Direction = DiagramPortDirection.In, Side = DiagramSide.Left },
                    new DiagramPortDefinition { Id = "out", Direction = DiagramPortDirection.Out, Side = DiagramSide.Right, Required = true }
                ],
                CreateContent = static c => new DiagramContent { Label = c.Value ?? "New card" }
            },
            IconNode("star", "Star", "sample:star") with
            {
                CreateContent = static c => new DiagramContent { Label = c.Value ?? String.Create(CultureInfo.InvariantCulture, $"Star {c.Snapshot.Nodes.Count(static x => x.Type == "star") + 1}") }
            },
            IconNode("triangle", "Triangle", "sample:triangle") with { GetTooltip = static box => box.Label is null ? null : $"Triangle: {box.Label}" },
            IconNode(PinId, "Pin", "sample:pin")
        ],
        GroupTypes =
        [
            new DiagramGroupType { Name = "frame", DisplayName = "Frame", Category = "group", Look = new DiagramLook { Icon = "sample:frame", Stroke = "#94A3B8" } },
            new DiagramGroupType { Name = "group", DisplayName = "Group", Category = "group", Look = new DiagramLook { Stroke = "#6366F1" } },
            new DiagramGroupType { Name = "dashed", DisplayName = "Dashed group", Category = "group", Look = new DiagramLook { Stroke = "#16A34A", Fill = "rgba(22, 163, 74, 0.06)", Dash = DiagramDash.Dashed } }
        ],
        Categories =
        [
            new DiagramCategory { Name = "shape", DisplayName = "Shapes" },
            new DiagramCategory { Name = "icon", DisplayName = "Icons" },
            new DiagramCategory { Name = "group", DisplayName = "Groups" }
        ],
        DefaultGroupType = "group",
        LinkTypes =
        [
            new DiagramLinkType { Name = "arrow", DisplayName = "Arrow" },
            new DiagramLinkType { Name = "line", DisplayName = "Line", TargetMarker = DiagramMarker.None },
            new DiagramLinkType { Name = "two-way", DisplayName = "Two-way", SourceMarker = DiagramMarker.Arrow },
            new DiagramLinkType { Name = "dashed", DisplayName = "Dashed", Look = new DiagramLook { Dash = DiagramDash.Dashed } },
            new DiagramLinkType { Name = "straight", DisplayName = "Straight", Form = DiagramLineForm.Straight },
            new DiagramLinkType { Name = "curve", DisplayName = "Curve", Form = DiagramLineForm.Curved }
        ],
        DefaultLinkType = "arrow",
        IconSets =
        [
            new DiagramIconSet
            {
                Prefix = "sample",
                Icons =
                [
                    new DiagramIcon { Id = "star", Body = StarIcon },
                    new DiagramIcon { Id = "triangle", Body = TriangleIcon },
                    new DiagramIcon { Id = "pin", Body = PinIcon },
                    new DiagramIcon { Id = "frame", Body = FrameIcon }
                ]
            }
        ]
    };

    public static Diagram Create()
    {
        var diagram = new Diagram(Schema);
        diagram.Add(Group("frame", "frame", 20, 20, 760, 420, null, "Frame"));
        diagram.Add(Group("group", "group", 160, 60, 600, 360, "frame", "Group"));
        diagram.Add(Group("left", "dashed", 180, 100, 270, 300, "group", "Dashed group 1"));
        diagram.Add(Group("right", "dashed", 470, 100, 270, 300, "group", "Dashed group 2"));
        diagram.Add(Icon(PinId, PinId, 46, 156, "frame", "Pin"));
        diagram.Add(Icon("star1", "star", 226, 146, "left", "Star 1"));
        diagram.Add(Icon("star2", "star", 226, 276, "left", "Star 2"));
        diagram.Add(Icon("triangle", "triangle", 576, 206, "right", "Long labels wrap to two lines"));
        diagram.Add(new DiagramNode { Id = "rect", Type = "rectangle", Bounds = new DiagramRect(330, 160, 100, 60), ParentId = "left", Label = "Rectangle" });
        diagram.Add(new DiagramNode { Id = "diamond", Type = "diamond", Bounds = new DiagramRect(500, 300, 100, 80), ParentId = "right", Label = "Diamond" });
        diagram.Add(new DiagramNode { Id = "ellipse", Type = "ellipse", Bounds = new DiagramRect(40, 600, 120, 60), Label = "Ellipse" });
        diagram.Add(new DiagramNode { Id = "hexagon", Type = "hexagon", Bounds = new DiagramRect(320, 660, 120, 80), Label = "Hexagon" });
        diagram.Add(new DiagramNode
        {
            Id = "card",
            Type = "card",
            Bounds = new DiagramRect(560, 600, 160, 60),
            Label = "Card",
            Texts = ImmutableDictionary<string, string>.Empty.Add("note", "Drawn by a template")
        });
        diagram.Connect(Link("pin-star1", "arrow", PinId, "star1"));
        diagram.Connect(Link("pin-star2", "line", PinId, "star2"));
        diagram.Connect(Link("star1-triangle", "arrow", "star1", "triangle"));
        diagram.Connect(Link("star2-triangle", "two-way", "star2", "triangle"));
        diagram.Connect(Link("rect-diamond", "dashed", "rect", "diamond"));
        diagram.Connect(Link("ellipse-hexagon", "curve", "ellipse", "hexagon"));
        diagram.Connect(Link("hexagon-card", "straight", "hexagon", "card"));
        diagram.ClearHistory();
        return diagram;
    }

    private static DiagramNodeType IconNode(string name, string displayName, string icon) => new()
    {
        Name = name,
        DisplayName = displayName,
        Category = "icon",
        Size = new DiagramSize(48, 48),
        Look = new DiagramLook { Icon = icon, Fill = "none", Stroke = "none" },
        Slots = [new DiagramLabelSlot { Name = "name", Placement = DiagramLabelPlacement.Below, Width = 110, MaxLines = 2 }]
    };

    private static DiagramGroup Group(string id, string type, double x, double y, double width, double height, string? parentId, string label) =>
        new() { Id = id, Type = type, Bounds = new DiagramRect(x, y, width, height), ParentId = parentId, Label = label };

    private static DiagramNode Icon(string id, string type, double x, double y, string parentId, string label) =>
        new() { Id = id, Type = type, Bounds = new DiagramRect(x, y, 48, 48), ParentId = parentId, Label = label };

    private static DiagramLink Link(string id, string type, string source, string target) =>
        new() { Id = id, Type = type, Source = new DiagramLinkEnd(source), Target = new DiagramLinkEnd(target) };
}
