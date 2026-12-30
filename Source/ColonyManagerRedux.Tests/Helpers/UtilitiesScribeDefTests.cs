// UtilitiesScribeDefTests.cs
// Copyright (c) 2026 Alexander Krivács Schrøder

using DevTools.Testing;

namespace ColonyManagerRedux.Tests;

/// <summary>
/// Definition collections are saved by def name so missing definitions from inactive mods can be
/// skipped without Scribe reporting a failed reference while loading a job template.
/// </summary>
[TestFixture(TestType.MainMenu)]
internal sealed class UtilitiesScribeDefTests
{
    private sealed class DefCollectionsHarness : IExposable
    {
        public HashSet<PawnKindDef> PawnKinds = [];
        public HashSet<ThingDef> ThingDefs = [];
        public List<TrainableDef>? TrainingTargets = [];
        public Dictionary<ThingDef, int> ReservedAmounts = [];

        public void ExposeData()
        {
            Utilities.Scribe_DefSet(ref PawnKinds, "pawnKinds");
            Utilities.Scribe_DefSet(ref ThingDefs, "thingDefs");
            Utilities.Scribe_DefList(ref TrainingTargets, "trainingTargets");
            Utilities.Scribe_DefKeyDictionary(ref ReservedAmounts, "reservedAmounts");
        }
    }

    [Test]
    [WarningsAllowed("during LoadingVars")]
    public static void MissingDefinitionsAreSkippedWithoutScribeReferenceErrors()
    {
        var missingPawnKind = new PawnKindDef { defName = "CMRTestMissingPawnKind" };
        var missingThingDef = new ThingDef { defName = "CMRTestMissingThingDef" };
        var missingTrainable = new TrainableDef { defName = "CMRTestMissingTrainableDef" };

        var source = new DefCollectionsHarness
        {
            PawnKinds = [PawnKindDefOf.Muffalo, missingPawnKind],
            ThingDefs = [ThingDefOf.Steel, missingThingDef],
            TrainingTargets = [TrainableDefOf.Obedience, missingTrainable],
            ReservedAmounts = new Dictionary<ThingDef, int>
            {
                [ThingDefOf.Steel] = 100,
                [missingThingDef] = 200,
            },
        };
        var xml = ScribeRoundTrip.Save(source);
        var loaded = new DefCollectionsHarness();

        var log = LogCapture.Run(() => ScribeRoundTrip.Load(xml, loaded));

        Expect.AreEqual(1, loaded.PawnKinds.Count);
        Expect.IsTrue(loaded.PawnKinds.Contains(PawnKindDefOf.Muffalo));
        Expect.AreEqual(1, loaded.ThingDefs.Count);
        Expect.IsTrue(loaded.ThingDefs.Contains(ThingDefOf.Steel));
        Expect.IsNotNull(loaded.TrainingTargets);
        Expect.AreEqual(1, loaded.TrainingTargets?.Count ?? 0);
        Expect.IsTrue(loaded.TrainingTargets?.Contains(TrainableDefOf.Obedience) == true);
        Expect.AreEqual(1, loaded.ReservedAmounts.Count);
        Expect.AreEqual(100, loaded.ReservedAmounts[ThingDefOf.Steel]);
        Expect.IsFalse(
            log.Any(entry =>
                entry.Type == LogType.Error
                && entry.Message.Contains("Could not load reference", StringComparison.Ordinal)
            ),
            "Missing definition names must not be sent through Scribe's Def resolver."
        );
    }
}
