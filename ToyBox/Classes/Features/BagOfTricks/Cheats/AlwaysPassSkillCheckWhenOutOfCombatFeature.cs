using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Modifiers;

namespace ToyBox.Features.BagOfTricks.Cheats;

[IsTested]
[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.BagOfTricks.Cheats.AlwaysPassSkillCheckWhenOutOfCombat")]
public partial class AlwaysPassSkillCheckWhenOutOfCombat : FeatureWithPatch {
    public override ref bool IsEnabled {
        get {
            return ref Settings.EnableAlwaysPassSkillCheckWhenOutOfCombat;
        }
    }
    [LocalizedString("ToyBox_Features_BagOfTricks_Cheats_AlwaysPassSkillCheckWhenOutOfCombat_Name", "Always Pass Skill Check When Out of Combat")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_BagOfTricks_Cheats_AlwaysPassSkillCheckWhenOutOfCombat_Description", "Party always pass skill check even at 0% success rate when out of combat.")]
    public override partial string Description { get; }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.BagOfTricks.Cheats.AlwaysPassSkillCheckWhenOutOfCombat";
        }
    }
    [HarmonyPatch(typeof(RulePerformSkillCheck), nameof(RulePerformSkillCheck.OnTrigger)), HarmonyPrefix]
    private static void RulePerformSkillCheck_OnTrigger_Patch(ref RulePerformSkillCheck __instance) {
        if (__instance.InitiatorUnit is MechanicEntity unit && unit.IsPlayerFaction && !unit.IsInCombat) {
            ValueModifiersManager bonusDC = __instance.DifficultyModifiers;
            bonusDC.Add(200, __instance, ModifierDescriptor.UntypedStackable);
        }
    }
}
