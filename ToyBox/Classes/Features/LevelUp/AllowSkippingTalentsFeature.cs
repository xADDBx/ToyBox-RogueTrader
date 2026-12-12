using Kingmaker.PubSubSystem.Core;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.CareerPath;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry;
using Kingmaker.UI.MVVM.VM.ServiceWindows.CharacterInfo.Sections.Careers.RankEntry.Feature;
using Kingmaker.UnitLogic.Levelup;
using Kingmaker.UnitLogic.Levelup.Selections;
using Kingmaker.UnitLogic.Progression.Paths;

namespace ToyBox.Features.LevelUp;

[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.LevelUp.AllowSkippingTalentsFeature")]
public partial class AllowSkippingTalentsFeature : FeatureWithPatch {
    public override ref bool IsEnabled {
        get {
            return ref Settings.EnableAllowSkippingTalents;
        }
    }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.LevelUp.AllowSkippingTalentsFeature";
        }
    }

    [LocalizedString("ToyBox_Features_LevelUp_AllowSkippingTalentsFeature_Name", "Allow Skipping Talents")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_LevelUp_AllowSkippingTalentsFeature_Description", "Allows leaving career talent selections blank during level-up. Click a selected talent again to clear it.")]
    public override partial string Description { get; }

    private static bool CanSkip(SelectionState selection) {
        return selection.Path is BlueprintCareerPath && TalentSelectionMultiplierFeature.IsTalentSelection(selection.Blueprint);
    }

    private static bool CanSkip(RankEntrySelectionVM row) {
        return row.NeedToSelect && row.IsValidSelection && !row.CareerPathVM.ReadOnly.Value && row.m_SelectionStateFeature.Value is { IsMade: false, IsValid: true } selection && CanSkip(selection) && ToyBoxUnitHelper.IsPartyOrPet(row.CareerPathVM.Unit);
    }

    [HarmonyPatch(typeof(RankEntrySelectionVM), nameof(RankEntrySelectionVM.SelectionMadeAndValid), MethodType.Getter), HarmonyPostfix]
    private static void RankEntrySelectionVM_SelectionMadeAndValid_Patch(RankEntrySelectionVM __instance, ref bool __result) {
        if (!__result) {
            __result = CanSkip(__instance);
        }
    }

    [HarmonyPatch(typeof(CareerPathVM), nameof(CareerPathVM.UpdateRanks)), HarmonyPostfix]
    private static void CareerPathVM_UpdateRanks_Patch(CareerPathVM __instance) {
        if (__instance.UnitProgressionVM?.CurrentRankEntryItem.Value is RankEntrySelectionVM row && row.CareerPathVM == __instance && CanSkip(row) && __instance.FeaturesToVisit.Remove(row)) {
            __instance.PointerItem.Value = __instance.FeaturesToVisit.FirstOrDefault();
        }
    }

    [HarmonyPatch(typeof(LevelUpManager), nameof(LevelUpManager.IsAllSelectionsMadeAndValid), MethodType.Getter), HarmonyPostfix]
    private static void LevelUpManager_IsAllSelectionsMadeAndValid_Patch(LevelUpManager __instance, ref bool __result) {
        if (!__result && !__instance.AutoCommit && ToyBoxUnitHelper.IsPartyOrPet(__instance.TargetUnit)) {
            __result = __instance.m_Selections.All(i => (i.IsMade || !i.CanSelectAny || CanSkip(i)) && i.IsValid);
        }
    }

    [HarmonyPatch(typeof(LevelUpManager), nameof(LevelUpManager.Commit)), HarmonyPostfix]
    private static void LevelUpManager_Commit_Patch(LevelUpManager __instance) {
        if (__instance.Path is BlueprintCareerPath && ToyBoxUnitHelper.IsPartyOrPet(__instance.TargetUnit)) {
            var targetRank = Math.Min(__instance.Path.Ranks, __instance.GetMaxAvailablePathRank());
            if (__instance.TargetUnit.Progression.GetPathRank(__instance.Path) < targetRank) {
                __instance.AdvancePathRankTo(__instance.TargetUnit, __instance.Path, targetRank);
                EventBus.RaiseEvent(__instance.TargetUnit, (Action<IChangeUnitLevel>)(h => h.HandleChangeUnitLevel()), true);
            }
        }
    }

    [HarmonyPatch(typeof(RankEntrySelectionFeatureVM), nameof(RankEntrySelectionFeatureVM.IsReadOnlyItem)), HarmonyPostfix]
    private static void RankEntrySelectionFeatureVM_IsReadOnlyItem_Patch(RankEntrySelectionFeatureVM __instance, ref bool __result) {
        if (__result && !__instance.Owner.CareerPathVM.ReadOnly.Value && __instance.Owner.NeedToSelect && ToyBoxUnitHelper.IsPartyOrPet(__instance.Owner.CareerPathVM.Unit)) {
            var canReach = __instance.Owner.CareerPathVM.AllSelections.TakeWhile(s => s != __instance.Owner).All(s => s.IsValidSelection && (!s.NeedToSelect || TalentSelectionMultiplierFeature.IsTalentSelection(s.m_SelectionFeature)));
            if (canReach) {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(RankEntrySelectionFeatureVM), nameof(RankEntrySelectionFeatureVM.Select)), HarmonyPrefix]
    private static bool RankEntrySelectionFeatureVM_Select_Patch(RankEntrySelectionFeatureVM __instance) {
        if (__instance.m_IsSelected && __instance.SelectionState.Value != null && !__instance.Owner.CareerPathVM.ReadOnly.Value && ToyBoxUnitHelper.IsPartyOrPet(__instance.Owner.CareerPathVM.Unit) && TalentSelectionMultiplierFeature.IsTalentSelection(__instance.Owner.m_SelectionFeature)) {
            __instance.m_SelectFeatureSelectionAction?.Invoke(null);
            RankEntrySelectionFeatureVM.UpdateUnitFacts(__instance.UnitProgressionVM?.LevelUpManager?.PreviewUnit ?? __instance.UnitProgressionVM?.Unit.Value);
            return false;
        }
        return true;
    }
}
