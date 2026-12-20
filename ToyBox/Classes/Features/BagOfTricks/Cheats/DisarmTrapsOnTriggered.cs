using Kingmaker.Designers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.PubSubSystem.Core;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.View.MapObjects.Traps;

namespace ToyBox.Features.BagOfTricks.Cheats;

[IsTested]
[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.BagOfTricks.Cheats.DisarmTrapsOnTriggered")]
public partial class DisarmTrapsOnTriggered : FeatureWithPatch {
    public override ref bool IsEnabled {
        get {
            return ref Settings.DisarmTrapsOnTriggered;
        }
    }
    [LocalizedString("ToyBox_Features_BagOfTricks_Cheats_DisarmTrapsOnTriggered_Name", "Disarm Traps on Triggered")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_BagOfTricks_Cheats_DisarmTrapsOnTriggered_Description", "Entering a trap zone will disarm traps instand of triggering them. Not compatible with feature: Prevent Traps from Triggering")]
    public override partial string Description { get; }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.BagOfTricks.Cheats.DisarmTrapsOnTriggered";
        }
    }
    [HarmonyPatch(typeof(TrapObjectData), nameof(TrapObjectData.TriggerTrap)), HarmonyPrefix]
    private static bool TrapObjectData_TriggerTrap_Patch(ref TrapObjectData __instance, ref BaseUnitEntity triggeringUnit) {
        //Copied from TrapObjectData.Interact(), only the part of successfully disarming traps.
        BaseUnitEntity user = triggeringUnit;
        TrapObjectData instanceNoRef = __instance;
        RulePerformSkillCheck rulePerformSkillCheck = GameHelper.TriggerSkillCheck(new RulePerformSkillCheck(user, __instance.DisarmSkill, __instance.DisableDC, false) {
            Voice = RulePerformSkillCheck.VoicingType.All
        }, null, false);
        if (rulePerformSkillCheck.ResultIsSuccess) {
            __instance.RunDisableActions(user);
            TrapObjectViewSettings settings = __instance.Settings;
            if (((settings != null) ? settings.DisabledSound : null) != "") {
                __instance.View.PostSoundEvent(__instance.Settings.DisabledSound);
            }
            __instance.Deactivate();
            EventBus.RaiseEvent<IDisarmTrapHandler>(user, delegate (IDisarmTrapHandler h) {
                h.HandleDisarmTrapSuccess(instanceNoRef.View);
            }, true);
            return false;
        }
        return false;
    }
}
