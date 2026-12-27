// Window_ReservedResourcePicker.cs
// Copyright (c) 2026 RimWorldLilly

using Lilly.Framework.Core;
using Lilly.Framework.UI;
using ilyvion.Laboratory.UI;

namespace ColonyManagerRedux.Managers;

/// <summary>
/// Selects additional resources whose stock should be reserved.
/// The mod/category/item navigation is provided by Lilly Framework.
/// </summary>
[HotSwappable]
internal sealed class Window_ReservedResourcePicker : Window
{
    private const float ButtonHeight = 38f;
    private const float ButtonWidth = 190f;

    private readonly Action<List<ThingDef>> _addSelected;
    private readonly Func<bool> _canAdd;
    private readonly ModCategoryTreeState _treeState = new();
    private readonly HashSet<string> _selectedKeys = new(StringComparer.Ordinal);
    private readonly List<ThingDef> _ingredients;
    private readonly List<ModCategoryTreeNode> _categories;
    private readonly List<ModCategoryTreeItem<ThingDef>> _items;

    /// <summary>
    /// Opens the picker for one production job's ingredient reservation overrides.
    /// </summary>
    public Window_ReservedResourcePicker(ManagerJob_Production job)
        : this(
            GetAvailableJobIngredients(job),
            selected =>
            {
                foreach (var def in selected)
                {
                    if (
                        !job.ReservedStockOverrides.ContainsKey(def)
                        && !job.ManagerSettings.ReservedStock.ContainsKey(def)
                    )
                    {
                        job.ReservedStockOverrides[def] = 0;
                    }
                }
            },
            () => job.Manager.JobTracker.HasJob(job)
        ) { }

    /// <summary>
    /// Opens the picker for the mod-wide production reserved-stock defaults.
    /// </summary>
    public Window_ReservedResourcePicker(ManagerSettings_Production settings)
        : this(
            GetAvailableDefaultResources(settings),
            selected =>
            {
                foreach (var def in selected)
                {
                    if (!settings.ReservedStock.ContainsKey(def))
                    {
                        settings.ReservedStock[def] = 0;
                    }
                }
            },
            () => true
        ) { }

    private Window_ReservedResourcePicker(
        List<ThingDef> ingredients,
        Action<List<ThingDef>> addSelected,
        Func<bool> canAdd
    )
    {
        _ingredients = ingredients;
        _addSelected = addSelected;
        _canAdd = canAdd;

        _categories = ModCategoryTreeFactory.FromThingCategories(
            _ingredients.SelectMany(def => def.thingCategories ?? [])
        );
        _items =
        [
            .. _ingredients.Select(def =>
                new ModCategoryTreeItem<ThingDef>(
                    DefIdentity.GetKey(def),
                    def.LabelCap.ToString(),
                    DefSelectionUtility.GetModGroupKey(def),
                    DefSelectionUtility.GetModGroupLabel(def),
                    def,
                    ModCategoryTreeFactory.GetThingCategoryKeys(def.thingCategories),
                    [def.defName]
                )
            ),
        ];

        doCloseX = true;
        forcePause = true;
        closeOnClickedOutside = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
    }

    private static List<ThingDef> GetAvailableJobIngredients(ManagerJob_Production job)
    {
        ArgumentNullException.ThrowIfNull(job);
        if (job.Recipe == null)
        {
            return [];
        }

        var alreadyReserved = job.ReservedStockOverrides.Keys
            .Concat(job.ManagerSettings.ReservedStock.Keys)
            .ToHashSet();
        return
        [
            .. ManagerJob_Production
                .AllRecipeIngredientOptions(job.Recipe)
                .Where(def => !alreadyReserved.Contains(def))
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static List<ThingDef> GetAvailableDefaultResources(
        ManagerSettings_Production settings
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        var candidateFilter = ThingFilter.CreateOnlyEverStorableThingFilter();
        return
        [
            .. candidateFilter
                .AllowedThingDefs.Where(def => !settings.ReservedStock.ContainsKey(def))
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase),
        ];
    }

    public override Vector2 InitialSize => new(900f, 620f);

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Small;
        Widgets.Label(
            new Rect(0f, 0f, inRect.width, Text.LineHeight),
            "ColonyManagerRedux.Production.ReservedStock.PickerTitle".Translate()
        );

        var searchRect = new Rect(0f, Text.LineHeight + 5f, inRect.width, 26f);
        ModCategoryTreeDrawer.DrawSearchAndFilter(searchRect, _treeState);

        var listTop = searchRect.yMax + 5f;
        var listHeight = inRect.height - listTop - ButtonHeight - 12f;
        var listRect = new Rect(0f, listTop, inRect.width, Mathf.Max(0f, listHeight));
        Widgets.DrawMenuSection(listRect);

        if (_items.Count == 0)
        {
            Widgets.Label(
                listRect.ContractedBy(8f),
                "ColonyManagerRedux.Production.ReservedStock.PickerEmpty".Translate()
            );
        }
        else
        {
            ModCategoryTreeDrawer.Draw(
                listRect.ContractedBy(3f),
                _items,
                _categories,
                _selectedKeys,
                _treeState,
                itemRowHeight: 28f,
                drawItem: (row, item, active, setSelected) =>
                {
                    if (active)
                    {
                        Widgets.DrawHighlightSelected(row);
                    }
                    else
                    {
                        Widgets.DrawHighlightIfMouseover(row);
                    }

                    bool next = active;
                    var checkboxPosition = new Vector2(
                        row.x + 4f,
                        row.y + Mathf.Max(0f, (row.height - 24f) * 0.5f)
                    );
                    Widgets.Checkbox(checkboxPosition, ref next);
                    if (next != active)
                    {
                        setSelected(next);
                    }

                    var iconRect = new Rect(row.x + 31f, row.y + 2f, 24f, 24f);
                    Widgets.DefIcon(iconRect, item.Value);

                    var labelRect = new Rect(
                        iconRect.xMax + 5f,
                        row.y + 2f,
                        Mathf.Max(0f, row.width - iconRect.xMax - 9f),
                        row.height - 4f
                    );
                    Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, item.Label));
                    if (Widgets.ButtonInvisible(labelRect))
                    {
                        setSelected(!active);
                    }
                },
                showModColumn: true,
                showBulkActions: true,
                showMissingItems: false
            );
        }

        var buttonY = inRect.height - ButtonHeight;
        var cancelRect = new Rect(
            inRect.width - (2f * ButtonWidth) - 8f,
            buttonY,
            ButtonWidth,
            ButtonHeight
        );
        var addRect = new Rect(
            inRect.width - ButtonWidth,
            buttonY,
            ButtonWidth,
            ButtonHeight
        );

        if (Widgets.ButtonText(cancelRect, "Cancel".Translate()))
        {
            Close();
        }

        var addLabel = "ColonyManagerRedux.Production.ReservedStock.PickerAdd".Translate()
            + " ("
            + _selectedKeys.Count
            + ")";
        if (
            IlyvionWidgets.DisableableButtonText(
                addRect,
                addLabel,
                enabled: _selectedKeys.Count > 0 && _canAdd()
            )
        )
        {
            _addSelected(
                [
                    .. _items
                        .Where(item => _selectedKeys.Contains(item.Key))
                        .Select(item => item.Value),
                ]
            );
            Close();
        }
    }
}