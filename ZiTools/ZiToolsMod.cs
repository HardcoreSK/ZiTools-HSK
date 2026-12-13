using HarmonyLib;
using UnityEngine;
using Verse;

namespace ZiTools;

public class ZiToolsMod : Mod
{
    public ZiToolsMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<ZiToolsSettings>();
        new Harmony("rimworld.maxzicode.zitools.mainconstructor").PatchAll(typeof(ZiToolsMod).Assembly);
    }

    public static ZiToolsSettings Settings { get; private set; }

    public override string SettingsCategory() => "ZiTools";

    public override void DoSettingsWindowContents(Rect inRect) => Settings.DrawControls(inRect);
}
