using Verse;

namespace ChooseYourOutfit;

public class Settings : ModSettings
{
	public bool disableAddedUI;
	public bool collapseByLayer = true;
	public bool syncFilter = true;
	public bool apparelListMode;
	public bool moveToBottom;
	public bool hideUnregistrable;
	public bool showAddBillsButton = true;
	public bool ignoreBillLimit;
	public bool showTooltips = true;
	public bool showResearchedButton = true;
	public bool currentlyResearched;
	public bool showInStorageButton = true;
	public bool currentlyInStorage;
	public bool applyHitPoints;
	public bool applyQuality;
	public bool showApparelCount = true;
	public bool addFloatMenu = true;
	public bool defaultManualPolicyOrder;

	public override void ExposeData()
	{
		Scribe_Values.Look(ref disableAddedUI, nameof(disableAddedUI));
		Scribe_Values.Look(ref collapseByLayer, nameof(collapseByLayer), true);
		Scribe_Values.Look(ref syncFilter, nameof(syncFilter), true);
		Scribe_Values.Look(ref apparelListMode, nameof(apparelListMode));
		Scribe_Values.Look(ref moveToBottom, nameof(moveToBottom));
		Scribe_Values.Look(ref hideUnregistrable, nameof(hideUnregistrable));
		Scribe_Values.Look(ref showAddBillsButton, nameof(showAddBillsButton), true);
		Scribe_Values.Look(ref ignoreBillLimit, nameof(ignoreBillLimit));
		Scribe_Values.Look(ref showTooltips, nameof(showTooltips), true);
		Scribe_Values.Look(ref currentlyResearched, nameof(currentlyResearched));
		Scribe_Values.Look(ref showResearchedButton, nameof(showResearchedButton), true);
		Scribe_Values.Look(ref currentlyInStorage, nameof(currentlyInStorage));
		Scribe_Values.Look(ref applyHitPoints, nameof(applyHitPoints));
		Scribe_Values.Look(ref applyQuality, nameof(applyQuality));
		Scribe_Values.Look(ref showInStorageButton, nameof(showInStorageButton), true);
		Scribe_Values.Look(ref showApparelCount, nameof(showApparelCount), true);
		Scribe_Values.Look(ref addFloatMenu, nameof(addFloatMenu), true);
		Scribe_Values.Look(ref defaultManualPolicyOrder, nameof(defaultManualPolicyOrder));
		base.ExposeData();
	}
}