using Kingmaker.Code.UI.MVVM.View.SurfaceCombat.PC;

namespace ToyBox.Features.BagOfTricks.QualityOfLife;

[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.BagOfTricks.QualityOfLife.PressToSkipCutsceneFeature")]
public partial class PressToSkipCutsceneFeature : FeatureWithPatch {
    public override ref bool IsEnabled {
        get {
            return ref Settings.EnablePressToSkipCutscene;
        }
    }
    [LocalizedString("ToyBox_Features_BagOfTricks_QualityOfLife_PressToSkipCutsceneFeature_Name", "Press To Skip Cutscenes")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_BagOfTricks_QualityOfLife_PressToSkipCutsceneFeature_Description", "Skips skippable cutscenes on a single press of the skip cutscene key instead of having to hold it.")]
    public override partial string Description { get; }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.BagOfTricks.QualityOfLife.PressToSkipCutsceneFeature";
        }
    }
    [HarmonyPatch(typeof(SurfaceHUDPCView), nameof(SurfaceHUDPCView.TrySkipCutscene)), HarmonyPrefix]
    private static bool SurfaceHUDPCView_TrySkipCutscene_Patch(SurfaceHUDPCView __instance, bool state) {
        if (state) {
            __instance.OnCutSceneDecline();
        }
        return false;
    }
}
