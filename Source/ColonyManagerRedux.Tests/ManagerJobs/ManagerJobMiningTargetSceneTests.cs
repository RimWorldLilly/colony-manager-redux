// ManagerJobMiningTargetSceneTests.cs
// Copyright (c) 2026 Alexander Krivács Schrøder

using ColonyManagerRedux.Managers;
using DevTools.Testing;

namespace ColonyManagerRedux.Tests;

/// <summary>
/// <see cref="ManagerJob_Mining.IsValidMiningTarget(Mineable?, bool)"/>: one rejection reason at
/// a time against a real steel vein, so a dropped or reordered condition is caught.
/// </summary>
[TestFixture(TestType.Playing)]
internal sealed class ManagerJobMiningTargetSceneTests
{
    private static ThingDef SteelVein => DefDatabase<ThingDef>.GetNamed("MineableSteel");

    private static IntVec3 CellWhere(ManagerScene scene, bool roofSupport) =>
        scene
            .Cells(20, 20, 20, 20)
            .First(c => ManagerJob_Mining.IsARoofSupport_Basic(c) == roofSupport);

    private static Mineable SpawnVein(ManagerScene scene, IntVec3? cell = null) =>
        (Mineable)scene.SpawnThing(SteelVein, cell ?? CellWhere(scene, roofSupport: false));

    [Test]
    public static void AllowedVeinWithYieldOnOpenGroundIsValid()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);

        Expect.IsTrue(job.IsValidMiningTarget(vein));
    }

    [Test]
    public static void NullTargetIsInvalid()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();

        Expect.IsFalse(job.IsValidMiningTarget(null));
    }

    [Test]
    public static void MineralNotAllowedByTheJobIsRejected()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);

        _ = job.AllowedMinerals.Remove(SteelVein);

        Expect.IsFalse(job.IsValidMiningTarget(vein));
    }

    [Test]
    public static void VeinWhoseYieldIsNotCountedIsRejected()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);

        job.TriggerThreshold.ThresholdFilter.SetAllow(ThingDefOf.Steel, false);

        Expect.IsFalse(job.IsValidMiningTarget(vein));
    }

    [Test]
    public static void AlwaysActiveCanMineWhenTheThresholdFilterHasNoSelections()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);

        job.TriggerThreshold.Op = Trigger_Threshold.Ops.NoThreshold;
        job.TriggerThreshold.IgnoreFilterWhenAlwaysActive = true;
        job.TriggerThreshold.ThresholdFilter.SetDisallowAll();

        Expect.IsTrue(job.IsValidMiningTarget(vein));
        Expect.IsTrue(job.GetCountInMineral(vein) > 0);
    }

    [Test]
    public static void DesignatedVeinIsOnlyValidWhenDesignatedTargetsAreIncluded()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        var designation = new Designation(vein, DesignationDefOf.Mine);
        scene.Map.designationManager.AddDesignation(designation);
        try
        {
            Expect.IsFalse(job.IsValidMiningTarget(vein));
            Expect.IsTrue(job.IsValidMiningTarget(vein, includeDesignated: true));
        }
        finally
        {
            scene.Map.designationManager.RemoveDesignation(designation);
        }
    }

    [Test]
    public static void VeinWithAnotherKindOfDesignationIsRejectedEvenWhenIncludingDesignated()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        var designation = new Designation(vein, DesignationDefOf.Haul);
        scene.Map.designationManager.AddDesignation(designation);
        try
        {
            Expect.IsFalse(job.IsValidMiningTarget(vein, includeDesignated: true));
        }
        finally
        {
            scene.Map.designationManager.RemoveDesignation(designation);
        }
    }

    [Test]
    public static void VeinOutsideTheMiningAreaIsRejectedAndInsideIsValid()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        job.MiningArea = scene.AddArea("CMRTest-mining", [vein.Position + new IntVec3(10, 0, 0)]);

        Expect.IsFalse(job.IsValidMiningTarget(vein), "Outside the area");

        job.MiningArea = scene.AddArea("CMRTest-mining-around", [vein.Position]);

        Expect.IsTrue(job.IsValidMiningTarget(vein), "Inside the area");
    }

    [Test]
    public static void InvertedMiningAreaExcludesItsOwnCells()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        job.MiningArea = scene.AddArea("CMRTest-mining-inverted", [vein.Position]);
        job.InvertMiningArea = true;

        Expect.IsFalse(job.IsValidMiningTarget(vein));
    }

    [Test]
    public static void VeinUnderAThickRoofIsRejectedUnlessThickRoofsAreAllowed()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        var roofGrid = scene.Map.roofGrid;
        var previousRoof = roofGrid.RoofAt(vein.Position);
        roofGrid.SetRoof(vein.Position, RoofDefOf.RoofRockThick);
        try
        {
            job.MineThickRoofs = false;
            Expect.IsFalse(job.IsValidMiningTarget(vein), "Thick roofs not allowed");

            job.MineThickRoofs = true;
            Expect.IsTrue(job.IsValidMiningTarget(vein), "Thick roofs allowed");
        }
        finally
        {
            roofGrid.SetRoof(vein.Position, previousRoof);
        }
    }

    [Test]
    public static void VeinUnderAThinRoofIsValidEvenWhenThickRoofsAreNotAllowed()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        var roofGrid = scene.Map.roofGrid;
        var previousRoof = roofGrid.RoofAt(vein.Position);
        roofGrid.SetRoof(vein.Position, RoofDefOf.RoofConstructed);
        try
        {
            job.MineThickRoofs = false;

            Expect.IsTrue(job.IsValidMiningTarget(vein));
        }
        finally
        {
            roofGrid.SetRoof(vein.Position, previousRoof);
        }
    }

    [Test]
    public static void VeinOnTheRoofSupportGridIsRejectedOnlyWhenTheCheckIsOn()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene, CellWhere(scene, roofSupport: true));

        job.CheckRoofSupport = true;
        Expect.IsFalse(job.IsValidMiningTarget(vein), "Check on");

        job.CheckRoofSupport = false;
        Expect.IsTrue(job.IsValidMiningTarget(vein), "Check off");
    }

    [Test]
    public static void AllowAllMineralsIsReappliedWhenTheTargetListIsRefreshed()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        job.MineralsLockedToMap = false;

        job.SetAllMineralsAllowed(true);
        Expect.IsTrue(job.AllowAllMinerals);
        job.AllowedMinerals.Clear();
        Expect.IsTrue(job.AllowedMineral(SteelVein));
        Expect.IsTrue(
            job.AllMinerals.All(job.IsMineralTargetAllowed),
            "The persisted allow-all mode should keep every mineral checkbox checked."
        );
        Expect.IsTrue(
            job.AllMinerals.All(job.IsMineralTargetAllowed),
            "The persisted allow-all mode should keep every mineral checkbox checked."
        );

        job.RefreshAllBuildingsAndMinerals();

        Expect.IsTrue(job.AllowAllMinerals);
        Expect.That(
            () => job.AllMinerals.All(job.AllowedMinerals.Contains),
            "Every mineral should remain allowed after refreshing the target list."
        );
    }

    [Test]
    public static void AllowAllBuildingsIsReappliedWhenTheTargetListIsRefreshed()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        job.BuildingsLockedToMap = false;

        job.SetAllBuildingsAllowed(true);
        Expect.IsTrue(job.AllowAllBuildings);
        job.AllowedBuildings.Clear();
        Expect.IsTrue(
            job.AllDeconstructibleBuildings.All(b => job.AllowedBuilding(b)),
            "The persisted allow-all mode should allow every deconstructible building."
        );
        Expect.IsTrue(
            job.AllDeconstructibleBuildings.All(job.IsBuildingTargetAllowed),
            "The persisted allow-all mode should keep every building checkbox checked."
        );
        Expect.IsTrue(
            job.AllDeconstructibleBuildings.All(job.IsBuildingTargetAllowed),
            "The persisted allow-all mode should keep every building checkbox checked."
        );

        job.RefreshAllBuildingsAndMinerals();

        Expect.IsTrue(job.AllowAllBuildings);
        Expect.That(
            () => job.AllDeconstructibleBuildings.All(job.AllowedBuildings.Contains),
            "Every deconstructible building should remain allowed after refreshing the target list."
        );
    }

    [Test]
    public static void LegacySaveWithEveryMineralSelectedRestoresAllowAllMode()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        job.MineralsLockedToMap = false;
        job.AllowedMinerals.UnionWith(job.AllMinerals);

        job.RestoreAllowAllTargetModesAfterLoad();

        Expect.IsTrue(job.AllowAllMinerals);
        Expect.IsTrue(job.AllMinerals.All(job.IsMineralTargetAllowed));
    }

    [Test]
    public static void LegacySaveWithEveryBuildingSelectedRestoresAllowAllMode()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        job.BuildingsLockedToMap = false;
        job.AllowedBuildings.UnionWith(job.AllDeconstructibleBuildings);

        job.RestoreAllowAllTargetModesAfterLoad();

        Expect.IsTrue(job.AllowAllBuildings);
        Expect.IsTrue(job.AllDeconstructibleBuildings.All(job.IsBuildingTargetAllowed));
    }

    [Test]
    public static void ChangingTheMiningAreaDoesNotClearAllowAllMinerals()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        job.SetAllMineralsAllowed(true);

        job.MiningArea = scene.AddArea("CMRTest-mining-first", [vein.Position]);
        job.MiningArea = scene.AddArea("CMRTest-mining-second", [vein.Position + new IntVec3(1, 0, 0)]);

        Expect.IsTrue(job.AllowAllMinerals);
        Expect.IsTrue(job.AllMinerals.All(job.AllowedMinerals.Contains));
    }

    [Test]
    public static void ManuallyChangingOneMineralTurnsOffAllowAllMode()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        job.SetAllMineralsAllowed(true);

        job.SetAllowMineral(SteelVein, false);

        Expect.IsFalse(job.AllowAllMinerals);
    }

    [Test]
    public static void FoggedVeinIsRejected()
    {
        using var scene = new ManagerScene();
        var job = scene.AddMiningJob();
        var vein = SpawnVein(scene);
        scene.Fog(vein.Position);
        Expect.IsFalse(job.IsValidMiningTarget(vein));
    }
}
