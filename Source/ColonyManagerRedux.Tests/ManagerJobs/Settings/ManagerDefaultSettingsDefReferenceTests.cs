// ManagerDefaultSettingsDefReferenceTests.cs
// Copyright (c) 2026 Alexander Krivács Schrøder

using ColonyManagerRedux;
using DevTools.Testing;

namespace ColonyManagerRedux.Tests;

/// <summary>
/// Cleanup for Def references persisted in global job defaults when a mod is removed.
/// </summary>
[TestFixture(TestType.MainMenu)]
internal sealed class ManagerDefaultSettingsDefReferenceTests
{
    private sealed class TestSettings : ManagerDefaultSettings
    {
        public override void DoTabContents(Rect rect) { }

        public static void RemoveUnavailableDefsForTest(
            HashSet<PawnKindDef> saved,
            IEnumerable<PawnKindDef> available
        ) => RemoveUnavailableDefs(saved, available);
    }

    [Test]
    public static void RemoveUnavailableDefsDropsMissingAndNullReferences()
    {
        HashSet<PawnKindDef> saved = [PawnKindDefOf.Muffalo, PawnKindDefOf.Thrumbo, null!];

        TestSettings.RemoveUnavailableDefsForTest(saved, [PawnKindDefOf.Muffalo]);

        Expect.AreEqual(1, saved.Count);
        Expect.IsTrue(saved.Contains(PawnKindDefOf.Muffalo));
        Expect.IsFalse(saved.Contains(PawnKindDefOf.Thrumbo));
    }
}
