using Kingmaker.Blueprints.Items.Equipment;
using Kingmaker.ElementsSystem.ContextData;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items.Slots;
using ToyBox.Classes.Infrastructure.Features;
using ToyBox.Infrastructure.Utilities;

namespace ToyBox.Infrastructure.Blueprints.BlueprintActions;

[IsTested]
public partial class AddMechadendriteBA : BlueprintActionFeature, IBlueprintAction<BlueprintItemMechadendrite>, INeedContextFeature<BaseUnitEntity> {
    [LocalizedString("ToyBox_Infrastructure_Blueprints_BlueprintActions_AddMechadendriteBA_Name", "Add Mechadendrite")]
    public override partial string Name { get; }
    [LocalizedString("ToyBox_Infrastructure_Blueprints_BlueprintActions_AddMechadendriteBA_Description", "Adds the specified mechadendrite to the specified unit.")]
    public override partial string Description { get; }

    public bool CanExecute(BlueprintItemMechadendrite blueprint, ActionParameter parameter) {
        if (parameter.UnitParam is BaseUnitEntity unit) {
            return !unit.Body.Mechadendrites.Any(slot => slot?.MaybeItem?.Blueprint == blueprint);
        } else {
            return false;
        }
    }
    public bool Execute(BlueprintItemMechadendrite blueprint, ActionParameter parameter) {
        LogExecution(blueprint, parameter);
        var ch = parameter.UnitParam!;
        var slot = new EquipmentSlot<BlueprintItemMechadendrite>(ch);
        ch.Body.Mechadendrites.Add(slot);
        using (ContextData<ItemSlot.IgnoreLock>.Request()) {
            ch.Body.TryInsertItem(blueprint, slot);
        }
        return true;
    }
    public bool? OnGui(BlueprintItemMechadendrite blueprint, bool isFeatureSearch, ActionParameter parameter) {
        bool? result = null;
        if (CanExecute(blueprint, parameter)) {
            _ = UI.Button(StyleActionString(m_AddLocalizedText, isFeatureSearch), () => {
                result = Execute(blueprint, parameter);
            });
        } else if (isFeatureSearch) {
            UI.Label(m_UnitAlreadyHasThisMechadendriteLocalizedText.Red().Bold());
        }
        return result;
    }
    public override void OnGui() {
        if (GetContext(out BlueprintItemMechadendrite? bp) && GetContext(out BaseUnitEntity? unit)) {
            _ = OnGui(bp!, true, new(unit));
        }
    }
    public bool GetContext(out BaseUnitEntity? context) {
        return ContextProvider.BaseUnitEntity(out context);
    }

    public bool GetContext(out BlueprintItemMechadendrite? context) {
        return ContextProvider.Blueprint(out context);
    }

    [LocalizedString("ToyBox_Infrastructure_Blueprints_BlueprintActions_AddMechadendriteBA_m_AddLocalizedText", "Equip Mechadendrite")]
    private static partial string m_AddLocalizedText { get; }
    [LocalizedString("ToyBox_Infrastructure_Blueprints_BlueprintActions_AddMechadendriteBA_m_UnitAlreadyHasThisMechadendriteLocalizedText", "Unit already has this Mechadendrite")]
    private static partial string m_UnitAlreadyHasThisMechadendriteLocalizedText { get; }
}
