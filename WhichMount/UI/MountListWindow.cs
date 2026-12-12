using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using WhichMount.ComponentInjector;

namespace WhichMount.UI;

#pragma warning disable CA1416

[InjectFields]
public class MountListWindow : Window, IPluginComponent, IInitializable
{
    private const string Title = "WhichMount List";
    private const float Width = 1400f;

    [Inject] private MountDatabaseTab _databaseTab;
    [Inject] private MountTracksTab _tracksTab;
    [Inject] private MountChatLinks _chatLinks;

    private bool _selectDatabaseTab;

    public MountListWindow() : base(Title, ImGuiWindowFlags.NoCollapse)
    {
        Size = new Vector2(Width, 620);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(Width, 175),
            MaximumSize = new Vector2(Width, float.MaxValue),
        };
    }

    public void Initialize()
    {
        _chatLinks.OpenDatabaseRequested = OpenDatabase;
    }

    public void OpenDatabase(string searchTerm)
    {
        _databaseTab.SetSearch(searchTerm);
        _selectDatabaseTab = true;
        IsOpen = true;
        BringToFront();
    }

    public override void Draw()
    {
        using var tabBar = ImRaii.TabBar("##MountListTabs");
        if (!tabBar)
            return;

        var databaseTabFlags = _selectDatabaseTab ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
        _selectDatabaseTab = false;

        using (var tab = ImRaii.TabItem("Mount Database", databaseTabFlags))
        {
            if (tab)
                _databaseTab.Draw();
        }

        using (var tab = ImRaii.TabItem("Mounts Track"))
        {
            if (tab)
                _tracksTab.Draw();
        }
    }

    public void Release()
    {
        _chatLinks.OpenDatabaseRequested = null;
    }
}

#pragma warning restore CA1416
