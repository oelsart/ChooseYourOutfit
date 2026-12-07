using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ChooseYourOutfit;

internal sealed class PolicyReorderWidget(bool manualOrder)
{
	private static readonly AccessTools.FieldRef<Dialog_ManagePolicies<ApparelPolicy>, QuickSearchWidget> Search =
		AccessTools.FieldRefAccess<Dialog_ManagePolicies<ApparelPolicy>, QuickSearchWidget>("quickSearch");

	private readonly List<ApparelPolicy> visible = [];
	private readonly List<ApparelPolicy> movable = [];
	private int groupId = -1;
	private int rowIndex;
	private float listingHeight;

	public bool ManualOrder { get; private set; } = manualOrder;

	public void BeginListing(Rect inRect, float headerOffset)
	{
		var sortRect = new Rect(inRect.x, inRect.yMax - Window.CloseButSize.y - 6f, 200f, 28f);
		var label = ManualOrder ? "CYO.PolicySort.Manual" : "CYO.PolicySort.Label";
		if (Widgets.ButtonText(sortRect, label.Translate()))
			ManualOrder = !ManualOrder;
		TooltipHandler.TipRegionByKey(sortRect, "CYO.Tip.PolicySort");
		if (!ManualOrder) return;
		rowIndex = 0;
		visible.Clear();
		movable.Clear();
		// Match the base dialog's header, search, new-policy button and margins.
		listingHeight = inRect.height - 174f - headerOffset - 2f * Window.CloseButSize.y;
		if (Event.current.type == EventType.Repaint)
			groupId = ReorderableWidget.NewGroup(Reorder, ReorderableDirection.Vertical, Rect.zero);
	}

	public void DrawRow(Dialog_ManagePolicies<ApparelPolicy> dialog, Rect row)
	{
		var policies = Current.Game.outfitDatabase.AllOutfits;
		if (rowIndex == 0 && policies.Count > 0)
		{
			visible.AddRange(policies.Where(p => Search(dialog).filter.Matches(p.label)));
			movable.AddRange(visible.Where(p => p != policies[0]));
		}

		var policy = visible[rowIndex++];
		if (policy == policies[0] || movable.Count < 2) return;

		var scrollbarWidth = visible.Count * 32f >= listingHeight ? 16f : 0f;
		var handle = new Rect(row.xMax - 26f - scrollbarWidth, row.y + 6f, 20f, 20f);
		var isMouseDown = Event.current.type is EventType.MouseDown;
		if (isMouseDown && (Event.current.button != 0 || !Mouse.IsOver(handle))) return;

		var dragging = ReorderableWidget.Reorderable(groupId, row);
		if (Event.current.type is EventType.Repaint && (Mouse.IsOver(row) && !isMouseDown || dragging))
			GUI.DrawTexture(handle, TexButton.DragHash);
		if (isMouseDown)
			Event.current.Use();
	}

	private void Reorder(int from, int to)
	{
		var policies = Current.Game.outfitDatabase.AllOutfits;
		var moved = movable[from];
		var target = to < movable.Count ? movable[to] : movable[^1];
		policies.Remove(moved);
		var index = policies.IndexOf(target);
		if (to == movable.Count) index++;
		policies.Insert(index, moved);
	}
}
