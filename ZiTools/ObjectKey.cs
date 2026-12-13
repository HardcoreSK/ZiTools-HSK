using Verse;

namespace ZiTools;

public readonly record struct ObjectKey(BuildableDef Def, ThingDef Stuff = null);
