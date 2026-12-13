using System.Collections.Generic;
using RimWorld;
using Verse;

namespace ZiTools;

public static class MapObjects
{
    public static Dictionary<ObjectKey, ObjectEntry> Scan(Map map)
    {
        var entries = new Dictionary<ObjectKey, ObjectEntry>();
        AddThings(map, entries);
        AddTerrains(map, entries);
        return entries;
    }

    public static void Locate(Map map, ObjectKey key, List<LocalTargetInfo> targets)
    {
        targets.Clear();
        if (key.Def is TerrainDef terrain)
            LocateTerrain(map, terrain, targets);
        else
            LocateThings(map, key, targets);
    }

    private static void AddThings(Map map, Dictionary<ObjectKey, ObjectEntry> entries)
    {
        foreach (var thing in map.listerThings.AllThings)
        {
            var inner = thing.GetInnerIfMinified();
            if (!IsListed(inner) || !IsRevealed(thing, map))
                continue;

            var key = new ObjectKey(inner.def, inner.Stuff);
            if (!entries.TryGetValue(key, out var entry))
            {
                entry = new ObjectEntry(key, CategoryOf(inner), sample: thing);
                entries.Add(key, entry);
            }

            entry.Add(inner);
        }
    }

    private static void AddTerrains(Map map, Dictionary<ObjectKey, ObjectEntry> entries)
    {
        var cellCounts = new int[DefDatabase<TerrainDef>.DefCount];
        for (var cell = 0; cell < map.cellIndices.NumGridCells; cell++)
        {
            if (!map.fogGrid.IsFogged(cell))
                cellCounts[map.terrainGrid.TerrainAt(cell).index]++;
        }

        foreach (var terrain in DefDatabase<TerrainDef>.AllDefsListForReading)
        {
            if (cellCounts[terrain.index] == 0)
                continue;

            var key = new ObjectKey(terrain);
            var entry = new ObjectEntry(key, ObjectCategory.Terrains);
            entry.Add(cellCounts[terrain.index]);
            entries.Add(key, entry);
        }
    }

    private static void LocateTerrain(Map map, TerrainDef terrain, List<LocalTargetInfo> targets)
    {
        for (var cell = 0; cell < map.cellIndices.NumGridCells; cell++)
        {
            if (map.terrainGrid.TerrainAt(cell) == terrain && !map.fogGrid.IsFogged(cell))
                targets.Add(map.cellIndices.IndexToCell(cell));
        }
    }

    private static void LocateThings(Map map, ObjectKey key, List<LocalTargetInfo> targets)
    {
        foreach (var thing in map.listerThings.AllThings)
        {
            var inner = thing.GetInnerIfMinified();
            if (inner?.def == key.Def && inner.Stuff == key.Stuff && IsListed(inner) && IsRevealed(thing, map))
                targets.Add(thing);
        }
    }

    private static bool IsListed(Thing thing) =>
        thing is not (null or Mote or Corpse { Bugged: true })
        && thing.def.drawerType != DrawerType.None
        && thing.def.showInSearch
        && !(thing is Pawn pawn && pawn.IsHiddenFromPlayer());

    private static bool IsRevealed(Thing thing, Map map)
    {
        if (thing.def.size == IntVec2.One)
            return !thing.Position.Fogged(map);

        foreach (var cell in thing.OccupiedRect())
        {
            if (cell.InBounds(map) && !cell.Fogged(map))
                return true;
        }

        return false;
    }

    private static ObjectCategory CategoryOf(Thing thing) => thing switch
    {
        Building => ObjectCategory.Buildings,
        Plant => ObjectCategory.Plants,
        Pawn => ObjectCategory.Pawns,
        Corpse => ObjectCategory.Corpses,
        _ => ObjectCategory.Others,
    };
}
