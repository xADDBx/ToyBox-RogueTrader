using Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.Common.CareerPathProgression.SelectionTabs;
using Kingmaker.UI.MVVM.View.ServiceWindows.CharacterInfo.Sections.Careers.PC.CareerPathProgression.SelectionTabs;
using Kingmaker.UnitLogic.Levelup;
using Kingmaker.UnitLogic.Progression.Paths;

namespace ToyBox.Features.LevelUp;

[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.LevelUp.AllowPartialLevelUpFeature")]
public partial class AllowPartialLevelUpFeature : FeatureWithPatch {
    public override ref bool IsEnabled {
        get {
            return ref Settings.EnableAllowPartialLevelUp;
        }
    }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.LevelUp.AllowPartialLevelUpFeature";
        }
    }

    [LocalizedString("ToyBox_Features_LevelUp_AllowPartialLevelUpFeature_Name", "Allow Partial Level Up")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_LevelUp_AllowPartialLevelUpFeature_Description", "Allows completing a career level-up at any time. Fully selected ranks are applied; the remaining ranks are kept for later. Selections in an unfinished rank are discarded. Does not work with the controller UI.")]
    public override partial string Description { get; }

    private static int m_CommitRank;

    private static int? GetPartialRank(LevelUpManager manager) {
        if (manager.AutoCommit || manager.Path is not BlueprintCareerPath || !ToyBoxUnitHelper.IsPartyOrPet(manager.TargetUnit) || manager.m_Selections.Any(s => !s.IsValid)) {
            return null;
        }
        var lastMadeRank = manager.m_Selections.LastOrDefault(s => s.IsMade)?.PathRank ?? 0;
        var firstOpen = manager.m_Selections.FirstOrDefault(s => !s.IsMade && s.CanSelectAny
            && !(Settings.EnableAllowSkippingTalents && s.PathRank <= lastMadeRank && AllowSkippingTalentsFeature.CanSkip(s)));
        var rank = firstOpen?.PathRank - 1;
        return rank > manager.TargetUnit.Progression.GetPathRank(manager.Path) ? rank : null;
    }

    #region Patches
    [HarmonyPatch(typeof(LevelUpManager), nameof(LevelUpManager.IsAllSelectionsMadeAndValid), MethodType.Getter), HarmonyPostfix]
    private static void LevelUpManager_IsAllSelectionsMadeAndValid_Patch(LevelUpManager __instance, ref bool __result) {
        __result = __result || GetPartialRank(__instance) != null;
    }

    [HarmonyPatch(typeof(LevelUpManager), nameof(LevelUpManager.Commit)), HarmonyPrefix]
    private static void LevelUpManager_Commit_Patch(LevelUpManager __instance) {
        m_CommitRank = GetPartialRank(__instance) ?? int.MaxValue;
        _ = __instance.m_Selections.RemoveAll(s => s.PathRank > m_CommitRank);
    }

    [HarmonyPatch(typeof(LevelUpManager), nameof(LevelUpManager.GetMaxAvailablePathRank)), HarmonyPostfix]
    private static void LevelUpManager_GetMaxAvailablePathRank_Patch(LevelUpManager __instance, ref int __result) {
        if (__instance.IsCommitted && !__instance.AutoCommit) {
            __result = Math.Min(__result, m_CommitRank);
        }
    }

    [HarmonyPatch(typeof(CareerPathSelectionTabsCommonView), nameof(CareerPathSelectionTabsCommonView.UpdateActiveTab)), HarmonyPostfix]
    private static void CareerPathSelectionTabsCommonView_UpdateActiveTab_Patch(CareerPathSelectionTabsCommonView __instance) {
        if (__instance is CareerPathSelectionTabsPCView view && view.m_ButtonsBlock && ToyBoxUnitHelper.IsPartyOrPet(view.ViewModel.Unit)) {
            view.m_ButtonsBlock.FinishButton.Interactable = view.ViewModel.CanCommit.Value;
        }
    }
    #endregion
}
