using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace ZiTools;

public sealed class ObjectEntry(ObjectKey key, ObjectCategory category, Thing sample = null)
{
    // CompRottable reports this many ticks when the temperature stops rotting
    private const int FrozenTicks = 72000000;
    private const float TerrainIconPadding = 2f;

    private string valueText;

    public ObjectKey Key => key;
    public ObjectCategory Category => category;
    public string Label { get; } = LabelOf(key);
    public int Count { get; private set; }
    public int Stacks { get; private set; }
    public int TicksUntilRot { get; private set; } = int.MaxValue;
    public string ValueText => valueText ??= BuildValueText();

    public void Add(int count)
    {
        Count += count;
        Stacks++;
    }

    public void Add(Thing thing)
    {
        Add(thing.stackCount);
        if (thing is Corpse corpse && corpse.GetComp<CompRottable>() is { Active: true, Stage: RotStage.Fresh } rottable)
            TicksUntilRot = Math.Min(TicksUntilRot, rottable.TicksUntilRotAtCurrentTemp);
    }

    public void DrawIcon(Rect rect)
    {
        if (key.Def is TerrainDef)
        {
            Widgets.DefIcon(rect.ContractedBy(TerrainIconPadding), key.Def);
            return;
        }

        var shown = sample is { Destroyed: false } ? sample.GetInnerIfMinified() : null;
        var drawnDef = shown is Corpse corpse ? corpse.InnerPawn?.def : (ThingDef)key.Def;
        // Large objects have an icon scale above 1 and would spill into the next rows
        var scale = drawnDef == null ? 1f : 1f / Mathf.Max(1f, GenUI.IconDrawScale(drawnDef));

        if (shown != null)
            Widgets.ThingIcon(rect, shown, scale: scale);
        else
            Widgets.DefIcon(rect, key.Def, key.Stuff, scale);
    }

    private static string LabelOf(ObjectKey key)
    {
        var label = key.Def.label ?? key.Def.defName;
        return key.Stuff == null ? label : $"{label} ({key.Stuff.LabelAsStuff})";
    }

    private string BuildValueText() => category switch
    {
        ObjectCategory.Terrains => Count.ToString(),
        ObjectCategory.Corpses => $"{RotText()} ({Stacks})",
        _ => Count == Stacks ? Count.ToString() : $"{Count} ({Stacks})",
    };

    private string RotText() => TicksUntilRot switch
    {
        int.MaxValue => "-",
        >= FrozenTicks => "CurrentlyFrozen".Translate(),
        _ => TicksUntilRot.ToStringTicksToDays(),
    };
}
