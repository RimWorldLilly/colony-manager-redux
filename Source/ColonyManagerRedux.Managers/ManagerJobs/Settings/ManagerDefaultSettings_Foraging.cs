// ManagerDefaultSettings_Foraging.cs
// Copyright (c) 2024–2025 Alexander Krivács Schrøder

using static ColonyManagerRedux.Constants;

namespace ColonyManagerRedux.Managers;

[HotSwappable]
internal sealed class ManagerDefaultSettings_Foraging : ManagerDefaultSettings
{
    public bool DefaultSyncFilterAndAllowed = true;
    public bool DefaultForceFullyMature;
    public HashSet<ThingDef> DefaultAllowedPlants = [];
    public bool DefaultInvertTargetFilter;
    public bool DefaultAllowAllTargets;
    public bool DefaultNoThreshold;
    public bool DefaultIgnoreFilterWhenAlwaysActive;

    private readonly QuickSearchWidget _plantSearch = new();
    private List<ThingDef>? _availablePlants;
    private List<ThingDef> AvailablePlants =>
        _availablePlants ??= [.. Utilities_Plants.GetForagingPlants(null)];

    public override void DoTabContents(Rect rect)
    {
        var panelRect = new Rect(rect.xMin, rect.yMin, rect.width, rect.height - Margin);

        Widgets_Section.BeginSectionColumn(
            panelRect,
            "Foraging.Settings",
            out var position,
            out var width
        );
        Widgets_Section.Section(
            ref position,
            width,
            DrawSyncFilterAndAllowed,
            LanguageData.ManagerSettings.DefaultThresholdSettings
        );
        Widgets_Section.Section(ref position, width, DrawTargetFilter, LanguageData.ManagerSettings.DefaultTargets);
        Widgets_Section.Section(ref position, width, DrawForceFullyMature);
        DoCompDefaultSettings(ref position, width);
        Widgets_Section.EndSectionColumn("Foraging.Settings", position);
    }

    public float DrawSyncFilterAndAllowed(Vector2 pos, float width)
    {
        var start = pos;
        Utilities.DrawToggle(
            ref pos,
            width,
            LanguageData.SyncFilterAndAllowed,
            LanguageData.Foraging.SyncFilterAndAllowed.Tip,
            ref DefaultSyncFilterAndAllowed
        );
        Utilities.DrawToggle(
            ref pos,
            width,
            LanguageData.Threshold.NoThreshold.Self,
            LanguageData.Threshold.NoThreshold.Tip,
            ref DefaultNoThreshold
        );
        if (DefaultNoThreshold)
        {
            Utilities.DrawToggle(
                ref pos,
                width,
                LanguageData.Threshold.IgnoreFilterWhenAlwaysActive.Self,
                LanguageData.Threshold.IgnoreFilterWhenAlwaysActive.Tip,
                ref DefaultIgnoreFilterWhenAlwaysActive
            );
        }
        return pos.y - start.y;
    }

    public float DrawTargetFilter(Vector2 pos, float width)
    {
        var start = pos;
        Utilities.DrawToggle(
            ref pos,
            width,
            LanguageData.Common.AllowAllTargets.Self,
            LanguageData.Common.AllowAllTargets.Tip,
            ref DefaultAllowAllTargets
        );
        Utilities.DrawToggle(
            ref pos,
            width,
            LanguageData.Common.InvertTargetFilter.Self,
            LanguageData.Common.InvertTargetFilter.Tip,
            ref DefaultInvertTargetFilter
        );
        pos.y += Utilities.DrawToggleDefList(
            pos,
            width,
            AvailablePlants,
            DefaultAllowedPlants.Contains,
            (plant, allow) =>
            {
                if (allow)
                {
                    _ = DefaultAllowedPlants.Add(plant);
                }
                else
                {
                    _ = DefaultAllowedPlants.Remove(plant);
                }
            },
            plant => plant.LabelCap.Resolve(),
            plant => new TipSignal(() => plant.description ?? plant.LabelCap.Resolve(), plant.GetHashCode()),
            (rect, plant) => Widgets.InfoCardButton(rect, plant),
            search: _plantSearch
        );
        return pos.y - start.y;
    }

    public float DrawForceFullyMature(Vector2 pos, float width)
    {
        var rowRect = new Rect(pos.x, pos.y, width, ListEntryHeight);
        Utilities.DrawToggle(
            rowRect,
            LanguageData.Foraging.ForceFullyMature.Self,
            LanguageData.Foraging.ForceFullyMature.Tip,
            ref DefaultForceFullyMature
        );

        return ListEntryHeight;
    }

    public override void ExposeData()
    {
        base.ExposeData();

        Scribe_Values.Look(ref DefaultSyncFilterAndAllowed, "defaultSyncFilterAndAllowed", true);
        Scribe_Values.Look(ref DefaultForceFullyMature, "defaultForceFullyMature", false);
        Scribe_Collections.Look(ref DefaultAllowedPlants, "defaultAllowedPlants", LookMode.Def);
        Scribe_Values.Look(ref DefaultInvertTargetFilter, "defaultInvertTargetFilter", false);
        Scribe_Values.Look(ref DefaultAllowAllTargets, "defaultAllowAllTargets", false);
        Scribe_Values.Look(ref DefaultNoThreshold, "defaultNoThreshold", false);
        Scribe_Values.Look(
            ref DefaultIgnoreFilterWhenAlwaysActive,
            "defaultIgnoreFilterWhenAlwaysActive",
            false
        );

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            DefaultAllowedPlants ??= [];
            RemoveUnavailableDefs(DefaultAllowedPlants, AvailablePlants);
        }
    }

    public override bool MigrateFrom(ManagerSettings legacy)
    {
        if (legacy is not ManagerSettings_Foraging old)
        {
            return false;
        }

        DefaultSyncFilterAndAllowed = old.DefaultSyncFilterAndAllowed;
        DefaultForceFullyMature = old.DefaultForceFullyMature;
        return true;
    }
}
