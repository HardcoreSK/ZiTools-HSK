using HarmonyLib;
using RimWorld;
using Verse;

namespace ZiTools;

[HarmonyPatch(typeof(PlaySettings), nameof(PlaySettings.DoPlaySettingsGlobalControls))]
public static class Patch_DoPlaySettingsGlobalControls
{
    public static void Postfix(WidgetRow row, bool worldView)
    {
        if (worldView || ZiToolsMod.Settings.replaceVanillaSearch)
            return;

        var isOpen = Find.WindowStack.IsOpen<ObjectSeekerWindow>();
        var shouldBeOpen = isOpen;
        row.ToggleableIcon(ref shouldBeOpen, Textures.Search, "ZiT_ObjectsSeekerLabel".Translate(), SoundDefOf.Mouseover_ButtonToggle);
        if (shouldBeOpen == isOpen)
            return;

        if (shouldBeOpen)
            Find.WindowStack.Add(new ObjectSeekerWindow());
        else
            Find.WindowStack.TryRemove(typeof(ObjectSeekerWindow), doCloseSound: false);
    }
}

[HarmonyPatch(typeof(WindowStack), nameof(WindowStack.Add))]
public static class Patch_WindowStack_Add
{
    public static void Prefix(ref Window window)
    {
        if (window is Dialog_MapSearch && ZiToolsMod.Settings.replaceVanillaSearch)
            window = new ObjectSeekerWindow();
    }
}
