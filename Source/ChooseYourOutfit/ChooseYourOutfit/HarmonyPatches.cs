using HarmonyLib;
using RimWorld;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using Verse;

namespace ChooseYourOutfit;

[StaticConstructorOnStartup]
internal static class HarmonyPatches
{
	public static Harmony Instance { get; }

	static HarmonyPatches()
	{
		Instance = new Harmony("com.harmony.rimworld.chooseyouroutfit");
		Instance.PatchAll(Assembly.GetExecutingAssembly());
	}
}

[HarmonyPatch(typeof(Dialog_ManagePolicies<ApparelPolicy>), "DoPolicyListing")]
internal static class Patch_ApparelPolicyListingOrder_DoPolicyListing
{
	internal static bool Applied { get; private set; }

	private static List<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		Applied = false;
		List<CodeInstruction> codes = [.. instructions];
		var matches = codes.Where(c => c.operand is MethodInfo method &&
		                              method.DeclaringType == typeof(Enumerable) &&
		                              method.Name == nameof(Enumerable.ThenBy)).ToList();
		var button = AccessTools.Method(typeof(Widgets), nameof(Widgets.ButtonInvisible));
		var buttons = codes.Where(c => c.Calls(button)).ToList();
		if (matches.Count != 1 || buttons.Count != 1)
		{
			Log.Error("[ChooseYourOutfit] Could not locate apparel policy listing hooks; policy reordering is disabled.");
			return codes;
		}

		ReplaceCall(matches[0], nameof(OrderPolicies));
		ReplaceCall(buttons[0], nameof(DrawRowButton));
		Applied = true;
		return codes;

		void ReplaceCall(CodeInstruction call, string method)
		{
			var loadDialog = new CodeInstruction(OpCodes.Ldarg_0)
				.MoveLabelsFrom(call)
				.MoveBlocksFrom(call);
			codes.Insert(codes.IndexOf(call), loadDialog);
			call.operand = AccessTools.Method(typeof(Patch_ApparelPolicyListingOrder_DoPolicyListing), method);
		}
	}

	private static IEnumerable<ApparelPolicy> OrderPolicies(IOrderedEnumerable<ApparelPolicy> policies,
		Func<ApparelPolicy, string> keySelector, Dialog_ManagePolicies<ApparelPolicy> dialog)
	{
		return dialog is Dialog_ManageApparelPoliciesEx ex && !ChooseYourOutfit.Settings.disableAddedUI &&
		       ex.policyReorderWidget.ManualOrder
			? Current.Game.outfitDatabase.AllOutfits
			: policies.ThenBy(keySelector);
	}

	private static bool DrawRowButton(Rect rect, bool doMouseoverSound, Dialog_ManagePolicies<ApparelPolicy> dialog)
	{
		if (dialog is Dialog_ManageApparelPoliciesEx ex && !ChooseYourOutfit.Settings.disableAddedUI &&
		    ex.policyReorderWidget.ManualOrder)
			ex.policyReorderWidget.DrawRow(dialog, rect);
		return Widgets.ButtonInvisible(rect, doMouseoverSound);
	}
}

//new Dialog_ManageApparelPoliciesをnew Dialog_ManageApparelPoliciesExに置き換える
[HarmonyPatch(typeof(PawnColumnWorker_Outfit), nameof(PawnColumnWorker_Outfit.DoHeader))]
internal static class Patch_PawnColumnWorker_Outfit_DoHeader
{
	private static List<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> codes = [.. instructions];
		//置き換え後のoperandとしてDialog_ManageApparelPoliciesExのコンストラクタを取得
		var operand = AccessTools.Constructor(typeof(Dialog_ManageApparelPoliciesEx), [typeof(Pawn)]);
		//Dialog_ManageApparelPoliciesのコンストラクタをoperandに持つNewobjの場所を検索
		var code = codes.Find(c =>
			c.opcode == OpCodes.Newobj && ((ConstructorInfo)c.operand).DeclaringType == typeof(Dialog_ManageApparelPolicies));
		//新しいoperandに置き換え
		code.operand = operand;
		return codes;
	}
}

//new Dialog_ManageApparelPoliciesをnew Dialog_ManageApparelPoliciesExに置き換え、渡すのをpawnにする
[HarmonyPatch]
internal static class Patch_PawnColumnWorker_Outfit_Button_GenerateMenu
{
	private static MethodInfo TargetMethod()
	{
		var m_WindowStack_Add = AccessTools.Method(typeof(WindowStack), nameof(WindowStack.Add));
		return AccessTools.FindIncludingInnerTypes(typeof(PawnColumnWorker_Outfit),
			t => t.GetMethods(AccessTools.all).FirstOrDefault(m =>
			{
				return m.Name.Contains("<Button_GenerateMenu>") &&
				       PatchProcessor.ReadMethodBody(m).Any(c => m_WindowStack_Add.Equals(c.Value));
			}));
	}

	private static List<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		List<CodeInstruction> codes = [.. instructions];
		//置き換え後のoperandとしてDialog_ManageApparelPoliciesExのコンストラクタを取得
		var operand = AccessTools.Constructor(typeof(Dialog_ManageApparelPoliciesEx), [typeof(Pawn)]);
		//Dialog_ManageApparelPoliciesのコンストラクタをoperandに持つNewobjの場所を検索
		var pos = codes.FindIndex(c =>
			c.opcode == OpCodes.Newobj && ((ConstructorInfo)c.operand).DeclaringType == typeof(Dialog_ManageApparelPolicies));
		//新しいoperandに置き換え
		codes[pos].operand = operand;
		//(pawn以下の).outfits.CurrentApparelPolicyを削除
		codes.RemoveAt(pos - 1);
		codes.RemoveAt(pos - 2);
		return codes;
	}
}

[HarmonyPatch]
internal static class Patch_DynamicPawnRenderNodeSetup_Apparel_GetDynamicNodes
{
	private static MethodInfo TargetMethod()
	{
		return AccessTools.FindIncludingInnerTypes(typeof(DynamicPawnRenderNodeSetup_Apparel), t =>
		{
			return !t.Name.Contains("<GetDynamicNodes>")
				? null
				: t.GetDeclaredMethods().FirstOrDefault(m => m.Name.Contains("MoveNext"));
		});
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator)
	{
		return new CodeMatcher(instructions, generator)
			.MatchStartForward(CodeMatch.Calls(AccessTools.Method(typeof(List<Apparel>), nameof(List<>.GetEnumerator))))
			.CreateLabel(out var label)
			.DeclareLocal(typeof(Dialog_ManageApparelPoliciesEx), out var window)
			.Insert(
				new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Find), nameof(Find.WindowStack))),
				new CodeInstruction(OpCodes.Callvirt,
					AccessTools.Method(typeof(WindowStack), nameof(WindowStack.WindowOfType))
						.MakeGenericMethod(typeof(Dialog_ManageApparelPoliciesEx))),
				new CodeInstruction(OpCodes.Stloc_S, window),
				new CodeInstruction(OpCodes.Ldloc_S, window),
				new CodeInstruction(OpCodes.Brfalse_S, label),
				new CodeInstruction(OpCodes.Ldloc_S, window),
				CodeInstruction.LoadField(typeof(Dialog_ManageApparelPoliciesEx),
					nameof(Dialog_ManageApparelPoliciesEx.inDialogPortraitRequest)),
				new CodeInstruction(OpCodes.Brfalse_S, label),
				new CodeInstruction(OpCodes.Pop),
				new CodeInstruction(OpCodes.Ldloc_S, window),
				CodeInstruction.LoadField(typeof(Dialog_ManageApparelPoliciesEx),
					nameof(Dialog_ManageApparelPoliciesEx.preApparelsApparel)))
			.InstructionEnumeration();
	}
}

[HarmonyPatch(typeof(PawnRenderTree), "AdjustParms")]
[HarmonyAfter("net.velc.rimworld.mod.hds")]
internal static class Patch_PawnRenderTree_AdjustParms
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator)
	{
		return new CodeMatcher(instructions, generator)
			.MatchStartForward(CodeMatch.Calls(AccessTools.Method(typeof(List<Apparel>), nameof(List<>.GetEnumerator))))
			.CreateLabel(out var label)
			.DeclareLocal(typeof(Dialog_ManageApparelPoliciesEx), out var window)
			.Insert(
				new CodeInstruction(OpCodes.Call, AccessTools.PropertyGetter(typeof(Find), nameof(Find.WindowStack))),
				new CodeInstruction(OpCodes.Callvirt,
					AccessTools.Method(typeof(WindowStack), nameof(WindowStack.WindowOfType))
						.MakeGenericMethod(typeof(Dialog_ManageApparelPoliciesEx))),
				new CodeInstruction(OpCodes.Stloc_S, window),
				new CodeInstruction(OpCodes.Ldloc_S, window),
				new CodeInstruction(OpCodes.Brfalse_S, label),
				new CodeInstruction(OpCodes.Ldloc_S, window),
				CodeInstruction.LoadField(typeof(Dialog_ManageApparelPoliciesEx),
					nameof(Dialog_ManageApparelPoliciesEx.inDialogPortraitRequest)),
				new CodeInstruction(OpCodes.Brfalse_S, label),
				new CodeInstruction(OpCodes.Pop),
				new CodeInstruction(OpCodes.Ldloc_S, window),
				CodeInstruction.LoadField(typeof(Dialog_ManageApparelPoliciesEx),
					nameof(Dialog_ManageApparelPoliciesEx.preApparelsApparel)))
			.InstructionEnumeration();
	}
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
internal static class Patch_Pawn_GetGizmos
{
	private static void Postfix(Pawn __instance, ref IEnumerable<Gizmo> __result)
	{
		if (__instance.IsFreeColonist)
		{
			__result = __result.AddItem(new Command_OpenCYODialog());
		}
	}
}