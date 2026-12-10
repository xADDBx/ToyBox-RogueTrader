using Kingmaker;
using Kingmaker.DLC;
using Kingmaker.Settings;
using Kingmaker.Stores;
using Kingmaker.Visual.Sound;

namespace ToyBox.Features.BagOfTricks.QualityOfLife;

[HarmonyPatch, ToyBoxPatchCategory("ToyBox.Features.BagOfTricks.QualityOfLife.RandomizeMainMenuThemeFeature")]
public partial class RandomizeMainMenuThemeFeature : FeatureWithPatch, INeedEarlyInitFeature {
    public override ref bool IsEnabled {
        get {
            return ref Settings.EnableRandomizeMainMenuTheme;
        }
    }
    [LocalizedString("ToyBox_Features_BagOfTricks_QualityOfLife_RandomizeMainMenuThemeFeature_Name", "Randomize Main Menu Theme")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Features_BagOfTricks_QualityOfLife_RandomizeMainMenuThemeFeature_Description", "Picks a random main menu theme (music and visuals) from the allowed pool each time the main menu is shown.")]
    public override partial string Description { get; }
    [LocalizedString("ToyBox_Features_BagOfTricks_QualityOfLife_RandomizeMainMenuThemeFeature_m_CustomizePoolLocalizedText", "Customize allowed themes")]
    private static partial string m_CustomizePoolLocalizedText { get; }

    protected override string HarmonyName {
        get {
            return "ToyBox.Features.BagOfTricks.QualityOfLife.RandomizeMainMenuThemeFeature";
        }
    }
    private static readonly MainMenuTheme[] m_AllThemes = [.. Enum.GetValues(typeof(MainMenuTheme)).Cast<MainMenuTheme>()];
    private static readonly Random m_Random = new();
    private bool m_IsCustomizing = false;
    public override void Disable() {
        base.Disable();
        SettingsRoot.Game.MainMenu.MainMenuTheme.ResetCache();
    }
    public override void OnGui() {
        base.OnGui();
        if (IsEnabled) {
            using (HorizontalScope()) {
                Space(40);
                using (VerticalScope()) {
                    _ = UI.DisclosureToggle(ref m_IsCustomizing, m_CustomizePoolLocalizedText);
                    if (m_IsCustomizing) {
                        foreach (var theme in m_AllThemes) {
                            var isAllowed = !Settings.ExcludedMainMenuThemes.Contains(theme);
                            if (UI.Toggle(GetThemeName(theme), null, ref isAllowed)) {
                                if (isAllowed) {
                                    _ = Settings.ExcludedMainMenuThemes.Remove(theme);
                                } else {
                                    _ = Settings.ExcludedMainMenuThemes.Add(theme);
                                }
                            }
                        }
                    }
                }
            }
        }
    }
    private static string GetThemeName(MainMenuTheme theme) {
        string? name = null;
        try {
            name = StoreManager.GetPurchasableDLCs().OfType<BlueprintDlc>().FirstOrDefault(dlc => dlc.MainMenuSettingsTag == theme)?.DlcDisplayName;
        } catch { }
        return string.IsNullOrEmpty(name) ? theme.ToString() : $"{name} ({theme})";
    }
    [HarmonyPatch(typeof(GameMainMenu), nameof(GameMainMenu.Awake)), HarmonyPostfix]
    private static void GameMainMenu_Awake_Patch() {
        var setting = SettingsRoot.Game.MainMenu.MainMenuTheme;
        MainMenuTheme[] pool = [.. m_AllThemes.Where(theme => !Settings.ExcludedMainMenuThemes.Contains(theme))];
        if (pool.Length == 0) {
            setting.ResetCache();
            return;
        }
        // Bruh
#pragma warning disable CA5394 // Do not use insecure randomness
        setting.m_CurrentValue = pool[m_Random.Next(pool.Length)];
#pragma warning restore CA5394 // Do not use insecure randomness
        setting.m_CurrentValueIsSet = true;
        SoundState.Instance?.MusicStateHandler.SetMusicState(MusicStateHandler.MusicState.MainMenu);
    }
}
