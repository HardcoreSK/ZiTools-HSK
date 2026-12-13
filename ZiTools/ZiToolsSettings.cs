using UnityEngine;
using Verse;

namespace ZiTools;

public class ZiToolsSettings : ModSettings
{
    private const int DefaultMaxArrows = 100;
    private const float MaxArrowsLimit = 500f;

    public bool replaceVanillaSearch = true;
    public bool showArrowsToSelectedObject = true;
    public bool arrowsOffscreenOnly = true;
    public int maxArrowsInScreen = DefaultMaxArrows;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref replaceVanillaSearch, "replaceVanillaSearch", defaultValue: true);
        Scribe_Values.Look(ref showArrowsToSelectedObject, "ShowArrowsToSelectedObject", defaultValue: true);
        Scribe_Values.Look(ref arrowsOffscreenOnly, "ArrowsOffscreenOnly", defaultValue: true);
        Scribe_Values.Look(ref maxArrowsInScreen, "MaxArrowsInScreen", DefaultMaxArrows);
    }

    public void DrawControls(Rect rect)
    {
        var listing = new Listing_Standard();
        listing.Begin(rect);
        listing.CheckboxLabeled("ZiT_ReplaceVanillaSearch".Translate(), ref replaceVanillaSearch, "ZiT_ReplaceVanillaSearchTip".Translate());
        listing.CheckboxLabeled("ZiT_ShowArrows".Translate(), ref showArrowsToSelectedObject);
        if (showArrowsToSelectedObject)
        {
            listing.CheckboxLabeled("ZiT_ArrowsOffscreenOnly".Translate(), ref arrowsOffscreenOnly);
            maxArrowsInScreen = Mathf.RoundToInt(listing.SliderLabeled(
                "ZiT_MaxArrows".Translate(maxArrowsInScreen),
                maxArrowsInScreen,
                min: 1f,
                max: MaxArrowsLimit,
                tooltip: "ZiT_MaxArrowsTip".Translate()));
        }

        listing.End();
    }
}
