using System.Collections.Generic;
using System.Linq;
using Verse;

namespace ZiTools;

public class ZiTools_GameComponent : GameComponent
{
    private readonly HashSet<ObjectKey> favourites = [];

    public ZiTools_GameComponent(Game game)
    {
    }

    public IReadOnlyCollection<ObjectKey> Favourites => favourites;

    public bool IsFavourite(ObjectKey key) => favourites.Contains(key);

    public void ToggleFavourite(ObjectKey key)
    {
        if (!favourites.Remove(key))
            favourites.Add(key);
    }

    public override void ExposeData()
    {
        var savedKeys = favourites.Select(key => new SavedKey(key)).ToList();
        Scribe_Collections.Look(ref savedKeys, "favourites", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.LoadingVars)
            return;

        favourites.Clear();
        favourites.UnionWith((savedKeys ?? []).Select(saved => saved.Key).Where(key => key.Def != null));
    }

    private sealed class SavedKey : IExposable
    {
        private ThingDef thing;
        private ThingDef stuff;
        private TerrainDef terrain;

        public SavedKey()
        {
        }

        public SavedKey(ObjectKey key)
        {
            thing = key.Def as ThingDef;
            stuff = key.Stuff;
            terrain = key.Def as TerrainDef;
        }

        public ObjectKey Key => thing != null ? new ObjectKey(thing, stuff) : new ObjectKey(terrain);

        public void ExposeData()
        {
            Scribe_Defs.Look(ref thing, "thing");
            Scribe_Defs.Look(ref stuff, "stuff");
            Scribe_Defs.Look(ref terrain, "terrain");
        }
    }
}
