using UnityEngine;
using Verse;

namespace ZiTools;

[StaticConstructorOnStartup]
public static class Textures
{
    public static readonly Texture2D Search = ContentFinder<Texture2D>.Get("UI/Lupa(not Pupa)");
    public static readonly Texture2D Refresh = ContentFinder<Texture2D>.Get("UI/Update Button");
    public static readonly Texture2D IconFavourites = ContentFinder<Texture2D>.Get("UI/Favourite Button");
    public static readonly Texture2D IconAll = ContentFinder<Texture2D>.Get("UI/All Button");
    public static readonly Texture2D IconBuildings = ContentFinder<Texture2D>.Get("UI/Designators/Deconstruct");
    public static readonly Texture2D IconTerrains = ContentFinder<Texture2D>.Get("UI/Designators/RemoveFloor");
    public static readonly Texture2D IconPlants = ContentFinder<Texture2D>.Get("Things/Plant/TreePine/TreePineA");
    public static readonly Texture2D IconPawns = ContentFinder<Texture2D>.Get("Things/Pawn/Animal/Muffalo/Muffalo_east");
    public static readonly Texture2D IconCorpses = ContentFinder<Texture2D>.Get("Things/Mote/ThoughtSymbol/Skull");
    public static readonly Texture2D IconOthers = ContentFinder<Texture2D>.Get("Things/Item/Chunk/ChunkSlag/MetalDebrisB");

    public static readonly Material MarkMaterial = MaterialPool.MatFrom("Designations/ObjectSeeker Mark", ShaderDatabase.MetaOverlay);
}
