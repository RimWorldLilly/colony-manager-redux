// ManagerDefaultSettings_Forestry.cs
// Copyright (c) 2024–2025 Alexander Krivács Schrøder

using static ColonyManagerRedux.Constants;

namespace ColonyManagerRedux.Managers;

[HotSwappable]
internal sealed class ManagerDefaultSettings_Forestry : ManagerDefaultSettings
{
    public bool DefaultSyncFilterAndAllowed = true;
    public ManagerJob_Forestry.ForestryJobType DefaultForestryJobType = ManagerJob_Forestry
        .ForestryJobType
        .Logging;
    public bool DefaultAllowSaplings;
    public HashSet<ThingDef> DefaultAllowedPlants = [];
    public bool DefaultInvertTargetFilter;
    public bool DefaultAllowAllTargets;
    public bool DefaultNoThreshold;
    public bool DefaultIgnoreFilterWhenAlwaysActive;

    private readonly QuickSearchWidget _plantSearch = new();
    private List<ThingDef>? _availablePlants;
    private ManagerJob_Forestry.ForestryJobType? _availablePlantsForType;
    private List<ThingDef> AvailablePlants
    {
        get
        {
            if (_availablePlants == null || _availablePlantsForType != DefaultForestryJobType)
            {
                _availablePlants = [
                    .. Utilities_Plants.GetForestryPlants(
                        null,
                        DefaultForestryJobType == ManagerJob_Forestry.ForestryJobType.ClearArea
                    ),
                ];
                _availablePlantsForType = DefaultForestryJobType;
            }
            return _availablePlants;
        }
    }

    public override void DoTabContents(Rect rect)
    {
        var panelRect = new Rect(rect.xMin, rect.yMin, rect.width, rect.height - Margin);

        Widgets_Section.BeginSectionColumn(
            panelRect,
            "Forestry.Settings",
            out var position,
            out var width
        );
        Widgets_Section.Section(
            ref position,
            width,
            DrawJobType,
            LanguageData.Forestry.ManagerSettings.DefaultJobType
        );
        Widgets_Section.Section(
            ref position,
            width,
            DrawSyncFilterAndAllowed,
            LanguageData.ManagerSettings.DefaultThresholdSettings
        );
        Widgets_Section.Section(ref position, width, DrawTargetFilter, LanguageData.ManagerSettings.DefaultTargets);
        Widgets_Section.Section(ref position, width, DrawAllowSaplings);
        DoCompDefaultSettings(ref position, width);
        Widgets_Section.EndSectionColumn("Forestry.Settings", position);
    }

    public float DrawSyncFilterAndAllowed(Vector2 pos, float width)
    {
        var start = pos;
        Utilities.DrawToggle(
            ref pos,
            width,
            LanguageData.SyncFilterAndAllowed,
            LanguageData.Forestry.SyncFilterAndAllowed.Tip,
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

    public float DrawJobType(Vector2 pos, float width)
    {
        // type of job;
        // clear clear area | logging
        var types = Enum.GetValues<ManagerJob_Forestry.ForestryJobType>();

        var cellWidth = width / types.Length;

        var cellRect = new Rect(pos.x, pos.y, cellWidth, ListEntryHeight);

        foreach (var type in types)
        {
            Utilities.DrawToggle(
                cellRect,
                LanguageData.Forestry.JobType.Of(type),
                LanguageData.Forestry.JobType.Tip(type),
                DefaultForestryJobType == type,
                () => DefaultForestryJobType = type,
                () => { },
                wrap: false
            );
            cellRect.x += cellWidth;
        }

        return ListEntryHeight;
    }

    public float DrawAllowSaplings(Vector2 pos, float width)
    {
        var rowRect = new Rect(pos.x, pos.y, width, ListEntryHeight);

        // NOTE: AllowSaplings logic is the reverse from the label that is shown to the user.
        Utilities.DrawToggle(
            rowRect,
            LanguageData.Forestry.AllowSaplings.Self,
            LanguageData.Forestry.AllowSaplings.Tip,
            !DefaultAllowSaplings,
            () => DefaultAllowSaplings = false,
            () => DefaultAllowSaplings = true
        );
        return ListEntryHeight;
    }

    public override void ExposeData()
    {
        base.ExposeData();

        Scribe_Values.Look(ref DefaultSyncFilterAndAllowed, "defaultSyncFilterAndAllowed", true);
        Scribe_Values.Look(
            ref DefaultForestryJobType,
            "defaultForestryJobType",
            ManagerJob_Forestry.ForestryJobType.Logging
        );
        Scribe_Values.Look(ref DefaultAllowSaplings, "defaultAllowSaplings", false);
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
        if (legacy is not ManagerSettings_Forestry old)
        {
            return false;
        }

        DefaultSyncFilterAndAllowed = old.DefaultSyncFilterAndAllowed;
        DefaultForestryJobType = old.DefaultForestryJobType;
        DefaultAllowSaplings = old.DefaultAllowSaplings;
        return true;
    }
}
