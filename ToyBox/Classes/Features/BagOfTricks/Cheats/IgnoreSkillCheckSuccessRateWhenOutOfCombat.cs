using Kingmaker.EntitySystem.Entities;
using Kingmaker.RuleSystem.Rules;

namespace ToyBox.Features.BagOfTricks.Cheats;

[IsTested]
[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.BagOfTricks.Cheats.IgnoreSkillCheckSuccessRateWhenOutOfCombatFeature")]
public partial class IgnoreSkillCheckSuccessRateWhenOutOfCombatFeature : FeatureWithPatch {
    public override ref bool IsEnabled {
        get {
            return ref Settings.EnableIgnoreSkillCheckSuccessRateWhenOutOfCombat;
        }
    }
    [LocalizedString("ToyBox_Features_BagOfTricks_Cheats_IgnoreSkillCheckSuccessRateWhenOutOfCombatFeature_Name", "Ignore Skill Check Success Rate When Out of Combat")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_BagOfTricks_Cheats_IgnoreSkillCheckSuccessRateWhenOutOfCombatFeature_Description", "When out of combat, party pass skill checks even at 0% success rate, unless they are doomed (by owlcat) to fail.")]
    public override partial string Description { get; }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.BagOfTricks.Cheats.IgnoreSkillCheckSuccessRateWhenOutOfCombatFeature";
        }
    }
    [HarmonyPatch(typeof(RulePerformSkillCheck), nameof(RulePerformSkillCheck.OnTrigger)), HarmonyPostfix]
    private static void RulePerformSkillCheck_OnTrigger_Patch(ref RulePerformSkillCheck __instance) {
        if (!IsResultEnsured(__instance) && IsSuitable(__instance.InitiatorUnit)) {
            __instance.ResultIsCriticalFail = false;
            __instance.ResultIsSuccess = true;
        }
    }

    [HarmonyPatch(typeof(RulePerformPartySkillCheck), nameof(RulePerformPartySkillCheck.Success), MethodType.Getter), HarmonyPostfix]
    private static void RulePerformPartySkillCheck_Success_Patch(ref RulePerformPartySkillCheck __instance, ref bool __result) {
        if (!IsResultEnsured(__instance.SkillCheck) && IsSuitable(__instance.InitiatorUnit)) {
            __result = true;
        }
    }

    private static bool IsResultEnsured(RulePerformSkillCheck chk) {
        return null != chk.EnsureSuccess    // null->normal; true->ensure success; false->ensure failure;
            || chk.Difficulty <= -200;
    }
    private static bool IsSuitable(BaseUnitEntity unit) {
        return null != unit
            && !unit.IsInCombat
            && ToyBoxUnitHelper.IsOfSelectedType(unit, UnitSelectType.Party);
    }
}
