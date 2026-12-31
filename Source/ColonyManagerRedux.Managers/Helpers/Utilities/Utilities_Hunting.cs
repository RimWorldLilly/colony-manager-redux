// Utilities_Hunting.cs
// Copyright Karel Kroeze, 2018-2020
// Copyright (c) 2024–2026 Alexander Krivács Schrøder

using static ColonyManagerRedux.Managers.ManagerJob_Hunting;

namespace ColonyManagerRedux.Managers;

[HotSwappable]
internal static class Utilities_Hunting
{
    public static int EstimatedMeatCount(this PawnKindDef? kind) =>
        kind?.race is { } race ? (int)race.GetStatValueAbstract(StatDefOf.MeatAmount) : 0;

    public static int EstimatedMeatCount(this Pawn? p) =>
        p is { Destroyed: false, def.race: not null } ? (int)p.GetStatValue(StatDefOf.MeatAmount) : 0;

    public static int EstimatedMeatCount(this Corpse? c) => EstimatedMeatCount(c?.InnerPawn);

    public static int EstimatedLeatherCount(this PawnKindDef? kind) =>
        kind?.race is { } race ? (int)race.GetStatValueAbstract(StatDefOf.LeatherAmount) : 0;

    public static int EstimatedLeatherCount(this Pawn? p) =>
        p is { Destroyed: false, def.race: not null }
            ? (int)p.GetStatValue(StatDefOf.LeatherAmount)
            : 0;

    public static int EstimatedLeatherCount(this Corpse? c) => EstimatedLeatherCount(c?.InnerPawn);

    public static int EstimatedYield(this PawnKindDef? kind, HuntingTargetResource resource) =>
        resource == HuntingTargetResource.Meat
            ? kind.EstimatedMeatCount()
            : kind.EstimatedLeatherCount();

    public static int EstimatedYield(this Pawn? p, HuntingTargetResource resource) =>
        resource == HuntingTargetResource.Meat ? p.EstimatedMeatCount() : p.EstimatedLeatherCount();

    public static int EstimatedYield(this Corpse? c, HuntingTargetResource resource) =>
        EstimatedYield(c?.InnerPawn, resource);

    internal static IEnumerable<PawnKindDef> GetMapPawnKindDefs(Map? map, bool animalsOnly = true)
    {
        List<PawnKindDef> pawnKinds = [];

        if (map is null)
        {
            CollectPawnKindSourceSafely(
                () => DefDatabase<PawnKindDef>.AllDefsListForReading,
                pawnKind => pawnKind,
                animalsOnly,
                "the PawnKindDef database",
                pawnKinds
            );
        }
        else
        {
            // Get all the wild animals on the map. Biome lookup can fail while a map is being
            // created or restored, so this source is optional.
            CollectPawnKindSourceSafely(
                () => GetWildAnimalsSafely(() => map.Biome.AllWildAnimals, map),
                pawnKind => pawnKind,
                animalsOnly,
                "the map's wild-animal list",
                pawnKinds
            );

            // Include visible pawns and corpses independently. A broken entry in one source must
            // not prevent the other sources, or the manager settings UI, from being used.
            CollectPawnKindSourceSafely(
                () => map.mapPawns.AllPawns,
                pawn =>
                {
                    if (pawn is null || (map.fogGrid?.IsFogged(pawn.Position) ?? true))
                    {
                        return null;
                    }

                    return pawn.kindDef;
                },
                animalsOnly,
                "the map's visible-pawn list",
                pawnKinds
            );

            CollectPawnKindSourceSafely(
                () => map.listerThings.ThingsInGroup(ThingRequestGroup.Corpse).OfType<Corpse>(),
                corpse => corpse?.InnerPawn?.kindDef,
                animalsOnly,
                "the map's corpse list",
                pawnKinds
            );
        }

        // Materialize here so a deferred source enumerator cannot throw later while the tab is
        // drawing. The combiner also removes duplicate kinds shared by multiple sources.
        return CombineAndOrderPawnKindSources(pawnKinds, [], []).ToList();
    }

    /// <summary>
    /// A PawnKindDef can remain in DefDatabase after a mod or one of its race definitions has
    /// disappeared. Do not use PawnKindDef.RaceProps here: its getter dereferences the race
    /// definition and can throw before a null-conditional operator gets control.
    /// </summary>
    internal static bool IsUsablePawnKindDef(PawnKindDef? pawnKind, bool animalsOnly = true)
    {
        if (pawnKind is null)
        {
            return false;
        }

        return !animalsOnly || (pawnKind.race?.race?.Animal ?? false);
    }

    /// <summary>
    /// Reads a target source without allowing one stale or malformed mod entry to abort the whole
    /// list. Errors while enumerating a source are isolated from the other sources.
    /// </summary>
    private static void CollectPawnKindSourceSafely<T>(
        Func<IEnumerable<T>> getSource,
        Func<T, PawnKindDef?> getPawnKind,
        bool animalsOnly,
        string sourceName,
        List<PawnKindDef> destination
    )
    {
        IEnumerable<T>? source;
        try
        {
            source = getSource();
        }
        catch (Exception ex)
        {
            LogWarningSafely($"Could not read {sourceName}; skipping that source. Exception: {ex}");
            return;
        }

        if (source is null)
        {
            return;
        }

        var skippedEntries = 0;
        Exception? firstEntryException = null;
        try
        {
            foreach (var entry in source)
            {
                try
                {
                    var pawnKind = getPawnKind(entry);
                    if (IsUsablePawnKindDef(pawnKind, animalsOnly))
                    {
                        destination.Add(pawnKind!);
                    }
                }
                catch (Exception ex)
                {
                    skippedEntries++;
                    firstEntryException ??= ex;
                }
            }
        }
        catch (Exception ex)
        {
            LogWarningSafely($"Could not finish reading {sourceName}; keeping entries already read. Exception: {ex}");
        }

        if (skippedEntries > 0)
        {
            LogWarningSafely(
                $"Skipped {skippedEntries} malformed entries from {sourceName}. First exception: {firstEntryException}"
            );
        }
    }

    private static void LogWarningSafely(string message)
    {
        try
        {
            ColonyManagerReduxMod.Instance.LogWarning(message);
        }
        catch
        {
            // Logging must not turn a recoverable missing-mod reference into another failure.
        }
    }

    /// <summary>
    /// Calls <paramref name="getWildAnimals"/> (normally <c>map.Biome.AllWildAnimals</c>) and
    /// returns an empty sequence instead of propagating an <see cref="ArgumentOutOfRangeException"/>.
    /// <c>Map.Biome</c> resolves the map's world tile via <c>Find.WorldGrid[map.Tile]</c>, which
    /// throws that exception for maps whose tile isn't (yet) registered in the world grid, e.g.
    /// camp maps still being generated/loaded; without this guard that exception aborts the
    /// entire <see cref="Manager"/> map component load. Split out from
    /// <see cref="GetMapPawnKindDefs"/> so the fallback behavior is unit-testable without a live
    /// <see cref="Map"/>.
    /// </summary>
    internal static IEnumerable<PawnKindDef> GetWildAnimalsSafely(
        Func<IEnumerable<PawnKindDef>> getWildAnimals,
        object? mapForLogging = null
    )
    {
        try
        {
            // Materialize inside the try block: a lazy biome iterator can throw during enumeration
            // rather than when the property is first accessed.
            return getWildAnimals()?.Where(pawnKind => pawnKind is not null).ToList() ?? [];
        }
        catch (Exception ex)
        {
            LogWarningSafely(
                $"Could not determine biome for map {mapForLogging} to get wild animals; "
                    + $"skipping. Exception: {ex}"
            );
            return [];
        }
    }

    /// <summary>
    /// Unions the three sources of on-map <see cref="PawnKindDef"/>s (biome wild animals, visible
    /// unfogged pawns, unfogged corpses), deduplicates, and orders by label. Split out from
    /// <see cref="GetMapPawnKindDefs"/> so the combine/dedupe/order logic is unit-testable without
    /// a live <see cref="Map"/>.
    /// </summary>
    internal static IEnumerable<PawnKindDef> CombineAndOrderPawnKindSources(
        IEnumerable<PawnKindDef> wild,
        IEnumerable<PawnKindDef> visible,
        IEnumerable<PawnKindDef> corpses
    ) =>
        wild.Concat(visible)
            .Concat(corpses)
            .Where(pkd => pkd != null)
            .Distinct()
            .OrderBy(pkd => pkd.label);

    /// <summary>
    /// Chooses the color of the manhunter-risk warning icon drawn next to an animal's toggle
    /// row: gray when the animal isn't allowed (the risk doesn't apply), otherwise red above a
    /// 25% manhunter-on-damage chance and orange below it.
    /// </summary>
    internal static Color GetManhunterIconColor(bool allowed, float manhunterOnDamageChance) =>
        !allowed ? Color.gray
        : manhunterOnDamageChance > 0.25 ? Color.red
        : Resources.Orange;

    /// <summary>
    /// Chooses the color of the venerated-animal icon drawn next to an animal's toggle row:
    /// gray when the animal isn't allowed, otherwise red when every colonist venerates it and
    /// orange when only some do.
    /// </summary>
    internal static Color GetVeneratedIconColor(bool allowed, bool allVenerated) =>
        !allowed ? Color.gray
        : allVenerated ? Color.red
        : Resources.Orange;
}
