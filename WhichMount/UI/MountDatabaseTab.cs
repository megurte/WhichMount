using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Common.Math;
using Dalamud.Bindings.ImGui;
using WhichMount.ComponentInjector;
using WhichMount.Models;
using WhichMount.Utils;
using static WhichMount.UI.MountTableWidgets;

namespace WhichMount.UI;

#pragma warning disable CA1416

[InjectFields]
public class MountDatabaseTab : IInitializable
{
    [Inject] private CacheContainer _cacheContainer;
    [Inject] private ITextureProvider _textureProvider;
    [Inject] private Configuration _configuration;
    [Inject] private MountChatLinks _chatLinks;
    [Inject] private StorePriceProvider _storePrices;

    private enum SortType
    {
        Alphabet,
        Id,
        Patch,
        Unlocked,
        Locked,
        MarketBoard,
    }

    private enum ToggleFilterState
    {
        Any,
        Yes,
        No,
    }

    private readonly record struct FilterState(string Search, bool SearchSources, int Expansion, ToggleFilterState Unlocked, 
                                               ToggleFilterState Obtainable, ToggleFilterState MarketBoard, ToggleFilterState CashShop, 
                                               int Category, SortType Sort);

    private const string AllCategories = "All";
    private const long UnlockRefreshMs = 1000;

    private static readonly (string Label, int Major)[] ExpansionFilters =
    [
        ("All", 0),
        (Expansions.ARealmReborn, 2),
        (Expansions.Heavensward, 3),
        (Expansions.Stormblood, 4),
        (Expansions.Shadowbringers, 5),
        (Expansions.Endwalker, 6),
        (Expansions.Dawntrail, 7),
    ];

    private List<MountModel> _mounts = [];
    private List<MountModel> _filtered = [];
    private string[] _categories = [AllCategories];
    private string _searchTerm = string.Empty;
    private bool _searchSources;
    private SortType _sortType = SortType.Alphabet;
    private int _expansionIndex;
    private int _categoryIndex;
    private ToggleFilterState _unlockedFilter;
    private ToggleFilterState _obtainableFilter;
    private ToggleFilterState _marketBoardFilter;
    private ToggleFilterState _cashShopFilter;
    private FilterState? _appliedFilter;
    private long _nextUnlockRefresh;
    private int _unlockedCount;

    public void Initialize()
    {
        _mounts = _cacheContainer.MountModels.Where(m => m.IconId != 0).ToList();
        _categories = _mounts.Select(m => m.AcquisitionType)
                             .Distinct()
                             .Order(StringComparer.OrdinalIgnoreCase)
                             .Prepend(AllCategories)
                             .ToArray();
        SortMounts();
    }

    public void SetSearch(string term)
    {
        ResetFilters();
        _searchTerm = term;
    }

    private void ResetFilters()
    {
        _searchTerm = string.Empty;
        _searchSources = false;
        _expansionIndex = 0;
        _categoryIndex = 0;
        _unlockedFilter = ToggleFilterState.Any;
        _obtainableFilter = ToggleFilterState.Any;
        _marketBoardFilter = ToggleFilterState.Any;
        _cashShopFilter = ToggleFilterState.Any;
    }

    public void Draw()
    {
        DrawSearchBar();
        ImGui.SameLine();
        DrawSortDropdown();
        ImGui.SameLine();
        DrawExpansionDropdown();
        ImGui.SameLine();
        DrawCurrencyDropdown();
        RefreshFiltered();
        ImGui.SameLine();
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 50);
        DrawUnlockCounter();

        DrawFilterRow();

        ImGui.Separator();

        ImGui.Text("Show columns:");
        ImGui.SameLine(); DrawCheckbox("Mount ID", () => _configuration.ShowDatabaseMountId, v => _configuration.ShowDatabaseMountId = v);
        ImGui.SameLine(); DrawCheckbox("Seats", () => _configuration.ShowDatabaseSeats, v => _configuration.ShowDatabaseSeats = v);
        ImGui.SameLine(); DrawCheckbox("Actions", () => _configuration.ShowDatabaseActions, v => _configuration.ShowDatabaseActions = v);
        ImGui.SameLine(); DrawCheckbox("Unique BGM", () => _configuration.ShowDatabaseUniqueBGM, v => _configuration.ShowDatabaseUniqueBGM = v);
        ImGui.SameLine(); DrawCheckbox("Market Board availability", () => _configuration.ShowDatabaseMBAvailable, v => _configuration.ShowDatabaseMBAvailable = v);
        ImGui.SameLine(); DrawCheckbox("Patch", () => _configuration.ShowDatabasePatch, v => _configuration.ShowDatabasePatch = v);
        ImGui.SameLine(); DrawCheckbox("Unlocked", () => _configuration.ShowDatabaseUnlockStatus, v => _configuration.ShowDatabaseUnlockStatus = v);

        var columnCount = 3;
        if (_configuration.ShowDatabaseMountId) columnCount++;
        if (_configuration.ShowDatabaseSeats) columnCount++;
        if (_configuration.ShowDatabaseActions) columnCount++;
        if (_configuration.ShowDatabaseUniqueBGM) columnCount++;
        if (_configuration.ShowDatabaseMBAvailable) columnCount++;
        if (_configuration.ShowDatabasePatch) columnCount++;
        if (_configuration.ShowDatabaseUnlockStatus) columnCount++;

        DrawTable(columnCount);
    }

    private void SortMounts()
    {
        Comparison<MountModel> byName = (a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        int ThenByName(int primary, MountModel a, MountModel b) => primary != 0 ? primary : byName(a, b);

        _mounts.Sort(_sortType switch
        {
            SortType.Id => (a, b) => a.Id.CompareTo(b.Id),
            SortType.Patch => _cacheContainer.PatchSort,
            SortType.Unlocked => (a, b) => ThenByName(b.IsMountUnlocked.CompareTo(a.IsMountUnlocked), a, b),
            SortType.Locked => (a, b) => ThenByName(a.IsMountUnlocked.CompareTo(b.IsMountUnlocked), a, b),
            SortType.MarketBoard => (a, b) => ThenByName(b.IsMarketBoardAvailable.CompareTo(a.IsMarketBoardAvailable), a, b),
            _ => byName,
        });
    }

    private void DrawUnlockCounter()
    {
        ImGui.Text($"Mounts Unlocked: {_unlockedCount} / {_mounts.Count}");
        if (_filtered.Count != _mounts.Count)
        {
            ImGui.SameLine();
            ImGui.TextDisabled($"(shown: {_filtered.Count})");
        }
    }

    private void DrawFilterRow()
    {
        DrawToggleFilter("Unlocked", "##UnlockedFilter", ref _unlockedFilter);
        ImGui.SameLine();
        DrawToggleFilter("Obtainable", "##ObtainableFilter", ref _obtainableFilter);
        ImGui.SameLine();
        DrawToggleFilter("Market Board", "##MarketBoardFilter", ref _marketBoardFilter);
        ImGui.SameLine();
        DrawToggleFilter("Mog Station", "##CashShopFilter", ref _cashShopFilter);
        ImGui.SameLine();
        DrawCategoryDropdown();
        ImGui.SameLine();
        ImGui.Checkbox("Search in sources", ref _searchSources);
        ImGui.SameLine();
        if (ImGui.Button("Reset filters"))
            ResetFilters();
    }

    private static void DrawToggleFilter(string label, string id, ref ToggleFilterState value)
    {
        ImGui.Text($"{label}:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(70 * ImGuiHelpers.GlobalScale);
        if (!ImGui.BeginCombo(id, value.ToString()))
            return;

        foreach (var option in Enum.GetValues<ToggleFilterState>())
        {
            if (ImGui.Selectable(option.ToString(), option == value))
                value = option;
        }

        ImGui.EndCombo();
    }

    private void DrawCategoryDropdown()
    {
        ImGui.Text("Category:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(180 * ImGuiHelpers.GlobalScale);
        if (!ImGui.BeginCombo("##CategoryFilter", _categories[_categoryIndex]))
            return;

        for (var i = 0; i < _categories.Length; i++)
        {
            if (ImGui.Selectable(_categories[i], i == _categoryIndex))
                _categoryIndex = i;
        }

        ImGui.EndCombo();
    }

    private void DrawSearchBar()
    {
        ImGui.Text("Search:");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(300);
        ImGui.InputText("##MountSearch", ref _searchTerm, 128);
    }

    private void DrawTable(int columnCount)
    {
        var filtered = _filtered;
        if (filtered.Count == 0)
        {
            ImGui.TextColored(Constants.RedTextColor, "No mounts found");
            return;
        }

        var flags = ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY;
        var tableSize = new Vector2(-1, ImGui.GetContentRegionAvail().Y);

        if (ImGui.BeginTable("MountsTable", columnCount, flags, tableSize))
        {
            ImGui.TableSetupScrollFreeze(0, 1);

            SetupTableColumns();

            DrawTableHeaders();

            foreach (var mount in filtered)
                DrawTableRow(mount);

            ImGui.EndTable();
        }
    }

    private void DrawTableRow(MountModel mount)
    {
        ImGui.TableNextRow(ImGuiTableRowFlags.None, RowHeight);

        AddIconColumn(_textureProvider, mount, _chatLinks);

        AddTextColumn(mount.Name);

        if (_configuration.ShowDatabaseMountId) AddTextColumn(mount.Id.ToString(), true);
        if (_configuration.ShowDatabaseSeats) AddTextColumn(mount.NumberSeats.ToString(), true);
        if (_configuration.ShowDatabaseActions) AddTextColumn(mount.HasActions ? "Yes" : "No", GetBooleanColor(mount.HasActions), true);
        if (_configuration.ShowDatabaseUniqueBGM) AddTextColumn(mount.HasUniqueMusic ? "Yes" : "No", GetBooleanColor(mount.HasUniqueMusic), true);
        if (_configuration.ShowDatabaseMBAvailable) AddTextColumn(mount.IsMarketBoardAvailable ? "Yes" : "No", GetBooleanColor(mount.IsMarketBoardAvailable), true);
        if (_configuration.ShowDatabasePatch) AddTextColumn(mount.Patch, true);
        if (_configuration.ShowDatabaseUnlockStatus) AddUnlockStatusColumn(mount.IsMountUnlocked);

        AddAcquiredByColumn(mount.AcquiredBy, _storePrices.GetConvertedPrice(mount));
    }

    private FilterState CurrentFilter()
    {
        return new FilterState(_searchTerm.Trim(), _searchSources, _expansionIndex, _unlockedFilter, _obtainableFilter, 
                               _marketBoardFilter, _cashShopFilter, _categoryIndex, _sortType);
    }

    private void RefreshFiltered()
    {
        var filter = CurrentFilter();
        var now = Environment.TickCount64;
        if (filter == _appliedFilter && now < _nextUnlockRefresh)
            return;

        _appliedFilter = filter;
        _nextUnlockRefresh = now + UnlockRefreshMs;
        _unlockedCount = _mounts.Count(m => m.IsMountUnlocked);
        _filtered = _mounts.Where(m => Matches(m, filter)).ToList();
    }

    private bool Matches(MountModel mount, FilterState filter)
    {
        var major = ExpansionFilters[filter.Expansion].Major;
        if (major != 0 && !MatchesExpansion(mount, major)) return false;
        if (filter.Category != 0 && mount.AcquisitionType != _categories[filter.Category]) return false;
        if (!MatchesFilterToggle(filter.Unlocked, mount.IsMountUnlocked)) return false;
        if (!MatchesFilterToggle(filter.Obtainable, mount.IsObtainable)) return false;
        if (!MatchesFilterToggle(filter.MarketBoard, mount.IsMarketBoardAvailable)) return false;
        if (!MatchesFilterToggle(filter.CashShop, mount.IsCashShop)) return false;
        return MatchesSearch(mount, filter);
    }

    private static bool MatchesFilterToggle(ToggleFilterState toggleFilterState, bool value)
        => toggleFilterState == ToggleFilterState.Any || (toggleFilterState == ToggleFilterState.Yes) == value;

    private static bool MatchesSearch(MountModel mount, FilterState filter)
    {
        if (filter.Search.Length == 0)
            return true;

        return mount.Name.Contains(filter.Search, StringComparison.OrdinalIgnoreCase)
               || (filter.SearchSources && mount.AcquiredBy.Contains(filter.Search, StringComparison.OrdinalIgnoreCase));
    }

    private static bool MatchesExpansion(MountModel mount, int major)
    {
        var patch = mount.Patch;
        var dot = patch.IndexOf('.');
        if (dot <= 0 || !int.TryParse(patch[..dot], out var patchMajor))
            return false;

        // 1.x legacy mounts count as ARR
        return major == 2 ? patchMajor <= 2 : patchMajor == major;
    }

    private void SetupTableColumns()
    {
        var scale = ImGuiHelpers.GlobalScale;
        ImGui.TableSetupColumn("Icon", ImGuiTableColumnFlags.WidthFixed, 64);
        ImGui.TableSetupColumn("Name", ImGuiTableColumnFlags.WidthFixed, 250f * scale);
        if (_configuration.ShowDatabaseMountId) ImGui.TableSetupColumn("Mount ID", ImGuiTableColumnFlags.WidthFixed, 70 * scale);
        if (_configuration.ShowDatabaseSeats) ImGui.TableSetupColumn("Seats", ImGuiTableColumnFlags.WidthFixed, 50 * scale);
        if (_configuration.ShowDatabaseActions) ImGui.TableSetupColumn("Actions", ImGuiTableColumnFlags.WidthFixed, 70 * scale);
        if (_configuration.ShowDatabaseUniqueBGM) ImGui.TableSetupColumn("Unique BGM", ImGuiTableColumnFlags.WidthFixed, 90 * scale);
        if (_configuration.ShowDatabaseMBAvailable) ImGui.TableSetupColumn("MB available", ImGuiTableColumnFlags.WidthFixed, 90 * scale);
        if (_configuration.ShowDatabasePatch) ImGui.TableSetupColumn("Patch", ImGuiTableColumnFlags.WidthFixed, 60 * scale);
        if (_configuration.ShowDatabaseUnlockStatus) ImGui.TableSetupColumn("Unlocked", ImGuiTableColumnFlags.WidthFixed, 70 * scale);
        ImGui.TableSetupColumn("Acquired By", ImGuiTableColumnFlags.WidthFixed, 746f * scale);
    }

    private void DrawTableHeaders()
    {
        ImGui.TableNextRow(ImGuiTableRowFlags.Headers);
        ImGui.TableNextColumn(); ImGui.TableHeader("Icon");
        ImGui.TableNextColumn(); ImGui.TableHeader("Name");
        if (_configuration.ShowDatabaseMountId) { ImGui.TableNextColumn(); ImGui.TableHeader("Mount ID"); }
        if (_configuration.ShowDatabaseSeats) AddCenteredHeader("Seats");
        if (_configuration.ShowDatabaseActions) AddCenteredHeader("Actions");
        if (_configuration.ShowDatabaseUniqueBGM) AddCenteredHeader("Unique BGM");
        if (_configuration.ShowDatabaseMBAvailable) AddCenteredHeader("MB available");
        if (_configuration.ShowDatabasePatch) AddCenteredHeader("Patch");
        if (_configuration.ShowDatabaseUnlockStatus) AddCenteredHeader("Unlocked");
        ImGui.TableNextColumn(); ImGui.TableHeader("Acquired By");
    }

    private void DrawCheckbox(string label, Func<bool> getter, Action<bool> setter)
    {
        var value = getter();
        if (ImGui.Checkbox(label, ref value))
        {
            setter(value);
            _configuration.Save();
        }
    }

    private void DrawSortDropdown()
    {
        ImGui.Text("Sort by:");
        ImGui.SameLine();

        ImGui.PushItemWidth(150);
        var sortTypeStr = _sortType.ToString();
        if (ImGui.BeginCombo("##SortType", sortTypeStr))
        {
            foreach (var type in Enum.GetValues<SortType>())
            {
                var isSelected = type == _sortType;
                if (ImGui.Selectable(type.ToString(), isSelected))
                {
                    _sortType = type;
                    SortMounts();
                }

                if (isSelected)
                    ImGui.SetItemDefaultFocus();
            }

            ImGui.EndCombo();
        }
    }

    private void DrawCurrencyDropdown()
    {
        ImGui.Text("Store price in:");
        ImGui.SameLine();

        ImGui.SetNextItemWidth(200 * ImGuiHelpers.GlobalScale);
        var selected = _storePrices.Selected;
        if (ImGui.BeginCombo("##StoreCurrency", selected?.Label ?? "None"))
        {
            if (ImGui.Selectable("None", selected == null))
                _storePrices.Select(null);

            foreach (var currency in Currencies.All)
            {
                if (ImGui.Selectable(currency.Label, currency == selected))
                    _storePrices.Select(currency);
            }

            ImGui.EndCombo();
        }

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip($"Approximate Online Store price converted from USD.\nExchange rates as of {Currencies.RatesDate}, updated with plugin releases.");
    }

    private void DrawExpansionDropdown()
    {
        ImGui.Text("Expansion:");
        ImGui.SameLine();

        ImGui.SetNextItemWidth(150);
        if (ImGui.BeginCombo("##ExpansionFilter", ExpansionFilters[_expansionIndex].Label))
        {
            for (var i = 0; i < ExpansionFilters.Length; i++)
            {
                var isSelected = i == _expansionIndex;
                if (ImGui.Selectable(ExpansionFilters[i].Label, isSelected))
                {
                    _expansionIndex = i;
                }

                if (isSelected)
                    ImGui.SetItemDefaultFocus();
            }

            ImGui.EndCombo();
        }
    }
}

#pragma warning restore CA1416
