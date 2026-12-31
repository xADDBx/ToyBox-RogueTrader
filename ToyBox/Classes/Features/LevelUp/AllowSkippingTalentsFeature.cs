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

    [LocalizedString("ToyBox_Features_LevelUp_AllowSkippingTalentsFeature_Name", "Allow Skipping Selections")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_LevelUp_AllowSkippingTalentsFeature_Description", "Choose whether to allow skipping talents, abilities, or both during career level-up. Click a selected talent or ability again to clear it.")]
    public override partial string Description { get; }

    [LocalizedString("ToyBox_Features_LevelUp_AllowSkippingTalentsFeature_Talents", "Talents")]
    private static partial string m_Talents { get; }
    [LocalizedString("ToyBox_Features_LevelUp_AllowSkippingTalentsFeature_Abilities", "Abilities")]
    private static partial string m_Abilities { get; }

    public override void OnGui() {
        base.OnGui();
        if (IsEnabled) {
            using (HorizontalScope()) {
                Space(25);
                _ = UI.Toggle(m_Talents, null, ref Settings.AllowSkippingTalents);
                _ = UI.Toggle(m_Abilities, null, ref Settings.AllowSkippingAbilities);
            }
        }
    }

    private static bool CanSkip(BlueprintSelection selection) {
        return (Settings.AllowSkippingTalents && TalentSelectionMultiplierFeature.IsTalentSelection(selection)) || (Settings.AllowSkippingAbilities && TalentSelectionMultiplierFeature.IsAbilitySelection(selection));
    }

    internal static bool CanSkip(SelectionState selection) {
        return selection.Path is BlueprintCareerPath && CanSkip(selection.Blueprint);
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
        if (__instance.m_Selections.Any(i => !i.IsMade && CanSkip(i)) && __instance.Path is BlueprintCareerPath && ToyBoxUnitHelper.IsPartyOrPet(__instance.TargetUnit)) {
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
            var canReach = __instance.Owner.CareerPathVM.AllSelections.TakeWhile(s => s != __instance.Owner).All(s => s.IsValidSelection && (!s.NeedToSelect || CanSkip(s.m_SelectionFeature)));
            if (canReach) {
                __result = false;
            }
        }
    }

    [HarmonyPatch(typeof(RankEntrySelectionFeatureVM), nameof(RankEntrySelectionFeatureVM.Select)), HarmonyPrefix]
    private static bool RankEntrySelectionFeatureVM_Select_Patch(RankEntrySelectionFeatureVM __instance) {
        if (__instance.m_IsSelected && __instance.SelectionState.Value != null && !__instance.Owner.CareerPathVM.ReadOnly.Value && ToyBoxUnitHelper.IsPartyOrPet(__instance.Owner.CareerPathVM.Unit) && CanSkip(__instance.Owner.m_SelectionFeature)) {
            __instance.m_SelectFeatureSelectionAction?.Invoke(null);
            RankEntrySelectionFeatureVM.UpdateUnitFacts(__instance.UnitProgressionVM?.LevelUpManager?.PreviewUnit ?? __instance.UnitProgressionVM?.Unit.Value);
            return false;
        }
        return true;
    }
}
