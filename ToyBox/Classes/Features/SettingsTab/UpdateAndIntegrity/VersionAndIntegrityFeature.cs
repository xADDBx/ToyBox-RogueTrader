using Kingmaker;
using UnityModManagerNet;

namespace ToyBox.Features.SettingsFeatures.UpdateAndIntegrity;

[IsTested]
[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.SettingsFeatures.UpdateAndIntegrity.VersionCompatabilityFeature")]
public partial class VersionCompatabilityFeature : FeatureWithPatch, INeedEarlyInitFeature {
    [LocalizedString("ToyBox_Features_UpdateAndIntegrity_VersionCompatabilityFeature_Name", "Enable Version Compatibility Check")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_UpdateAndIntegrity_VersionCompatabilityFeature_Description", "Check whether the current mod version is compatible with the current game version")]
    public override partial string Description { get; }

    public override ref bool IsEnabled {
        get {
            return ref Settings.EnableVersionCompatibilityCheck;
        }
    }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.SettingsFeatures.UpdateAndIntegrity.VersionCompatabilityFeature";
        }
    }

    [HarmonyPatch(typeof(GameMainMenu), nameof(GameMainMenu.Awake)), HarmonyPrefix]
    private static void GameMainMenu_Awake_Prefix() {
        if (VersionChecker.ResultOfCheck.HasValue && !VersionChecker.ResultOfCheck.Value) {
            Main.ModEntry.Info.DisplayName = "ToyBox ".Yellow().SizePercent(120) + m_ModVersionIsNotCompatibleWithThi.Red().Bold().SizePercent(140);
            Main.ModEntry.mErrorOnLoading = true;
            Main.ModEntry.OnGUI = _ => UpdaterFeature.UpdaterGUI();
        }
    }
    [HarmonyPatch(typeof(UnityModManager.UI), MethodType.Constructor), HarmonyPostfix]
    private static void UnityModManager_UI_Postfix(UnityModManager.UI __instance) {
        if (VersionChecker.ResultOfCheck.HasValue && !VersionChecker.ResultOfCheck.Value) {
            __instance.ShowModSettings = UnityModManager.ModEntries.FindIndex(mod => mod == Main.ModEntry);
            m_IsCausingUnload = true;
            _ = Main.ModEntry.OnUnload(Main.ModEntry);
            m_IsCausingUnload = false;
        }
    }
    private static bool m_IsCausingUnload = false;
    public override void Unload() {
        if (!m_IsCausingUnload) {
            base.Unload();
        }
    }
    [LocalizedString("ToyBox_Features_SettingsFeatures_UpdateAndIntegrity_VersionCompatabilityFeature_ModVersionIsNotCompatibleWithThi", "Mod Version is not compatible with this game version!")]
    private static partial string m_ModVersionIsNotCompatibleWithThi { get; }
}
