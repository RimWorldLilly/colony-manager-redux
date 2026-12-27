// Window_ReservedResourcePicker.cs
// Copyright (c) 2026 RimWorldLilly

using Lilly.Framework.Core;
using Lilly.Framework.UI;
using ilyvion.Laboratory.UI;

namespace ColonyManagerRedux.Managers;

/// <summary>
/// Selects additional ingredients whose stock this production job should reserve.
/// The mod/category/item navigation is provided by Lilly Framework.
/// </summary>
[HotSwappable]
internal sealed class Window_ReservedResourcePicker : Window
{
    private const float ButtonHeight = 38f;
    private const float ButtonWidth = 190f;

    private readonly ManagerJob_Production _job;
    private readonly ModCategoryTreeState _treeState = new();
    private readonly HashSet<string> _selectedKeys = new(StringComparer.Ordinal);
    private readonly List<ThingDef> _ingredients;
    private readonly List<ModCategoryTreeNode> _categories;
    private readonly List<ModCategoryTreeItem<ThingDef>> _items;

    public Window_ReservedResourcePicker(ManagerJob_Production job)
    {
        _job = job ?? throw new ArgumentNullException(nameof(job));
        if (job.Recipe == null)
        {
            _ingredients = [];
        }
        else
        {
            var alreadyReserved = job.ReservedStockOverrides.Keys
                .Concat(job.ManagerSettings.ReservedStock.Keys)
                .ToHashSet();
            _ingredients =
            [
                .. ManagerJob_Production
                    .AllRecipeIngredientOptions(job.Recipe)
                    .Where(def => !alreadyReserved.Contains(def))
                    .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase),
            ];
        }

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
                showModColumn: true,
                showBulkActions: true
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
                enabled: _selectedKeys.Count > 0 && _job.Manager.JobTracker.HasJob(_job)
            )
        )
        {
            foreach (var item in _items.Where(item => _selectedKeys.Contains(item.Key)))
            {
                if (
                    !_job.ReservedStockOverrides.ContainsKey(item.Value)
                    && !_job.ManagerSettings.ReservedStock.ContainsKey(item.Value)
                )
                {
                    _job.ReservedStockOverrides[item.Value] = 0;
                }
            }
            Close();
        }
    }
}
