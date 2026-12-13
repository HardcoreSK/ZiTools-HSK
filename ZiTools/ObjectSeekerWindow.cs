using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace ZiTools;

public sealed class ObjectSeekerWindow : Window
{
    private const float BottomOffset = 150f;
    private const float TitleHeight = 36f;
    private const float SearchHeight = 24f;
    private const float Gap = 4f;
    private const float RowHeight = 22f;
    private const float ScrollbarWidth = 16f;
    private const float TabSize = 50f;
    private const float TabGap = 1f;
    private const int TabColumns = 2;
    private const int TabRows = 4;
    private const float TabsWidth = TabColumns * (TabSize + TabGap);
    private const float TabsHeight = TabRows * (TabSize + TabGap);
    private const float ButtonIconScale = 0.85f;
    private const int FocusSearchOnFrame = 2;

    private static readonly Color SelectedTabColor = new(1f, 0.9f, 0f);
    private static ObjectCategory category = ObjectCategory.All;

    private readonly QuickSearchWidget search = new();
    private readonly ZiTools_GameComponent favourites = Current.Game.GetComponent<ZiTools_GameComponent>();
    private readonly Dictionary<string, string> truncatedLabels = [];
    private readonly CategoryTab[] tabs =
    [
        new(ObjectCategory.Favourites, "ZiT_FavoritesCategoryLabel", Textures.IconFavourites),
        new(ObjectCategory.All, "ZiT_AllCategoryLabel", Textures.IconAll),
        new(ObjectCategory.Buildings, "ZiT_BuildingCategoryLabel", Textures.IconBuildings),
        new(ObjectCategory.Terrains, "ZiT_TerrainCategoryLabel", Textures.IconTerrains),
        new(ObjectCategory.Plants, "ZiT_PlantCategoryLabel", Textures.IconPlants),
        new(ObjectCategory.Pawns, "ZiT_PawnsCategoryLabel", Textures.IconPawns),
        new(ObjectCategory.Corpses, "ZiT_CorpsesCategoryLabel", Textures.IconCorpses),
        new(ObjectCategory.Others, "ZiT_OtherCategoryLabel", Textures.IconOthers),
    ];

    private Map map;
    private Dictionary<ObjectKey, ObjectEntry> entries = [];
    private List<ObjectEntry> rows = [];
    private ObjectMarkers markers;
    private Vector2 scrollPosition;
    private int openFrames;

    public ObjectSeekerWindow()
    {
        doCloseX = true;
        preventDrawTutor = true;
        draggable = true;
        preventCameraMotion = false;
        closeOnAccept = false;
    }

    public override Vector2 InitialSize => new(400f, 280f);

    public override QuickSearchWidget CommonSearchWidget => search;

    private CategoryTab CurrentTab => Array.Find(tabs, tab => tab.Category == category);

    public override void PreOpen()
    {
        base.PreOpen();
        Rescan();
    }

    public override void PostClose()
    {
        base.PostClose();
        Deselect();
    }

    public override void Notify_CommonSearchChanged()
    {
        scrollPosition = Vector2.zero;
        UpdateRows();
    }

    public override void WindowUpdate()
    {
        base.WindowUpdate();
        openFrames++;

        if (WorldRendererUtility.WorldSelected)
        {
            Close();
            return;
        }

        if (Find.CurrentMap != map)
            Rescan();

        markers?.Draw();
    }

    public override void DoWindowContents(Rect inRect)
    {
        // Focusing on the first frame would type the hotkey that opened the window
        if (openFrames == FocusSearchOnFrame)
            search.Focus();

        var tabsRect = new Rect(inRect.xMax - TabsWidth, inRect.yMax - TabsHeight, TabsWidth, TabsHeight);
        var listRect = new Rect(inRect) { yMin = TitleHeight + SearchHeight + Gap, xMax = tabsRect.x - Gap };

        using (new TextBlock(GameFont.Medium))
            Widgets.Label(new Rect(inRect) { height = TitleHeight }, "ZiT_ObjectsSeekerLabel".Translate());

        DrawRefreshButton(new Rect(listRect.xMax - SearchHeight, TitleHeight, SearchHeight, SearchHeight));
        DrawTabLabel(new Rect(tabsRect) { yMin = 0f, yMax = tabsRect.y });
        DrawTabs(tabsRect);

        if (rows.Count == 0)
            Widgets.Label(listRect, "ZiT_NotFoundString".Translate(CurrentTab.Label));
        else
            DrawList(listRect);
    }

    protected override void SetInitialSizeAndPosition()
    {
        var size = InitialSize;
        windowRect = new Rect(UI.screenWidth - size.x, UI.screenHeight - size.y - BottomOffset, size.x, size.y).Rounded();
    }

    protected override Rect QuickSearchWidgetRect(Rect winRect, Rect inRect) =>
        new(inRect.x, inRect.y + TitleHeight, inRect.width - TabsWidth - SearchHeight - 2f * Gap, SearchHeight);

    private static int CompareByLabel(ObjectEntry first, ObjectEntry second) =>
        string.Compare(first.Label, second.Label, StringComparison.CurrentCulture);

    private static int CompareByRot(ObjectEntry first, ObjectEntry second)
    {
        var order = first.TicksUntilRot.CompareTo(second.TicksUntilRot);
        return order != 0 ? order : CompareByLabel(first, second);
    }

    private static void DrawIcon(Rect rect, ObjectEntry entry)
    {
        try
        {
            entry.DrawIcon(rect);
        }
        catch (Exception exception)
        {
            Log.ErrorOnce($"Objects seeker: cannot draw the icon of {entry.Key.Def}: {exception}", entry.Key.GetHashCode());
        }
    }

    private void Rescan()
    {
        map = Find.CurrentMap;
        entries = map == null ? [] : MapObjects.Scan(map);

        if (markers != null)
        {
            var key = markers.Key;
            Deselect();
            if (entries.ContainsKey(key))
                markers = new ObjectMarkers(map, key);
        }

        UpdateRows();
    }

    private void UpdateRows()
    {
        var listed = category switch
        {
            ObjectCategory.Favourites => favourites.Favourites.Select(FavouriteEntry),
            ObjectCategory.All => entries.Values,
            _ => entries.Values.Where(entry => entry.Category == category),
        };

        rows = [.. listed.Where(entry => search.filter.Matches(entry.Label))];
        rows.Sort(category == ObjectCategory.Corpses ? CompareByRot : CompareByLabel);
        search.noResultsMatched = rows.Count == 0;
        truncatedLabels.Clear();
    }

    private ObjectEntry FavouriteEntry(ObjectKey key) =>
        entries.TryGetValue(key, out var entry) ? entry : new ObjectEntry(key, ObjectCategory.Others);

    private void DrawRefreshButton(Rect rect)
    {
        if (Widgets.ButtonImageWithBG(rect, Textures.Refresh, rect.size * ButtonIconScale))
        {
            Rescan();
            SoundDefOf.PageChange.PlayOneShotOnCamera();
        }

        TooltipHandler.TipRegionByKey(rect, "ZiT_UpdateButtonLabel");
        MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Category);
    }

    private void DrawTabLabel(Rect rect)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight))
        {
            var label = $"{CurrentTab.Label} ({rows.Count})";
            rect.xMin = rect.xMax - Text.CalcSize(label).x - Gap;
            Widgets.Label(rect, label);
        }
    }

    private void DrawTabs(Rect rect)
    {
        for (var index = 0; index < tabs.Length; index++)
        {
            var column = index % TabColumns;
            var row = index / TabColumns;
            var position = rect.position + new Vector2(column, row) * (TabSize + TabGap);
            DrawTab(new Rect(position, new Vector2(TabSize, TabSize)), tabs[index]);
        }
    }

    private void DrawTab(Rect rect, CategoryTab tab)
    {
        var isSelected = tab.Category == category;
        Widgets.DrawBoxSolid(rect, isSelected ? Color.black : Widgets.WindowBGFillColor);
        using (new TextBlock(isSelected ? SelectedTabColor : Color.white))
            Widgets.DrawBox(rect, thickness: isSelected ? 3 : 2);

        if (Widgets.ButtonImage(rect.ScaledBy(ButtonIconScale), tab.Icon))
        {
            category = tab.Category;
            scrollPosition = Vector2.zero;
            UpdateRows();
            SoundDefOf.Click.PlayOneShotOnCamera();
        }

        TooltipHandler.TipRegion(rect, tab.Label);
        MouseoverSounds.DoRegion(rect, SoundDefOf.Mouseover_Category);
    }

    private void DrawList(Rect rect)
    {
        var headerRect = new Rect(rect) { height = RowHeight, width = rect.width - ScrollbarWidth };
        var valueHeader = category == ObjectCategory.Corpses ? "ZiT_TimeUntilRotted" : "ZiT_CellsCountLabel";
        Widgets.Label(headerRect, "ZiT_NameLabel".Translate());
        using (new TextBlock(TextAnchor.UpperRight))
            Widgets.Label(headerRect, valueHeader.Translate());

        var bodyRect = new Rect(rect) { yMin = headerRect.yMax };
        var viewRect = new Rect(0f, 0f, bodyRect.width - ScrollbarWidth, rows.Count * RowHeight);
        Widgets.BeginScrollView(bodyRect, ref scrollPosition, viewRect);

        var firstRow = Mathf.Max(0, Mathf.FloorToInt(scrollPosition.y / RowHeight));
        var lastRow = Mathf.FloorToInt((scrollPosition.y + bodyRect.height) / RowHeight);
        // Clicking a star in the favourites tab shortens the list during the loop
        for (var index = firstRow; index <= lastRow && index < rows.Count; index++)
            DrawRow(new Rect(0f, index * RowHeight, viewRect.width, RowHeight), rows[index], isOdd: index % 2 == 1);

        Widgets.EndScrollView();
    }

    private void DrawRow(Rect rect, ObjectEntry entry, bool isOdd)
    {
        var iconRect = rect.LeftPartPixels(RowHeight);
        var starRect = rect.RightPartPixels(RowHeight);
        var selectRect = new Rect(rect) { xMax = starRect.x };
        var valueRect = new Rect(selectRect) { xMin = starRect.x - Text.CalcSize(entry.ValueText).x - Gap };
        var labelRect = new Rect(rect) { xMin = iconRect.xMax + Gap, xMax = valueRect.x - Gap };

        if (isOdd)
            Widgets.DrawLightHighlight(rect);

        if (markers?.Key == entry.Key)
            Widgets.DrawHighlightSelected(selectRect);
        else
            Widgets.DrawHighlightIfMouseover(selectRect);

        DrawIcon(iconRect, entry);
        Widgets.Label(labelRect, entry.Label.Truncate(labelRect.width, truncatedLabels));
        Widgets.Label(valueRect, entry.ValueText);
        TooltipHandler.TipRegion(labelRect, entry.Label);

        if (Widgets.ButtonInvisible(selectRect))
            ToggleSelected(entry);

        var starColor = favourites.IsFavourite(entry.Key) ? Color.yellow : Color.white;
        if (Widgets.ButtonImage(starRect.ScaledBy(ButtonIconScale), Textures.IconFavourites, starColor))
            ToggleFavourite(entry);
    }

    private void ToggleSelected(ObjectEntry entry)
    {
        if (markers?.Key == entry.Key)
        {
            Deselect();
            SoundDefOf.Designate_PlanRemove.PlayOneShotOnCamera();
            return;
        }

        if (entry.Count == 0)
        {
            SoundDefOf.ClickReject.PlayOneShotOnCamera();
            return;
        }

        Deselect();
        markers = new ObjectMarkers(map, entry.Key);
        markers.JumpToNearest();
        SoundDefOf.Designate_PlanAdd.PlayOneShotOnCamera();
    }

    private void ToggleFavourite(ObjectEntry entry)
    {
        favourites.ToggleFavourite(entry.Key);
        if (category == ObjectCategory.Favourites)
            UpdateRows();
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
    }

    private void Deselect()
    {
        markers?.Dispose();
        markers = null;
    }

    private sealed class CategoryTab(ObjectCategory category, string labelKey, Texture2D icon)
    {
        public ObjectCategory Category => category;
        public Texture2D Icon => icon;
        public string Label { get; } = labelKey.Translate();
    }
}
