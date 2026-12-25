using System.Collections.Generic;
using static TypedMetadataValue;

public class ItemActionEntryStorePouch : BaseItemActionEntry
{

    // ####################################################################
    // ####################################################################

    readonly XUiC_ItemStack Controller;
    private readonly ItemValue Pouch;
    private readonly ItemStack Stack;
    private readonly string PouchName;

    // ####################################################################
    // ####################################################################

    public ItemActionEntryStorePouch(XUiC_ItemStack controller, ItemStack stack, ItemValue pouch) :
        base(controller, "lblContextActionStorePouch", "ui_game_symbol_pouch_in", GamepadShortCut.DPadLeft)
    {
        Stack = stack;
        Pouch = pouch;
        Controller = controller;
        PouchName = Pouch?.ItemClass?.Name;
    }

    // ####################################################################
    // ####################################################################

    private bool IsBagable(ItemClass item)
    {
        if (!item.IsBlock()) return item.Properties.GetBool(PouchName);
        else return item.GetBlock().Properties.GetBool(PouchName);
    }

    // ####################################################################
    // ####################################################################

    public override void OnActivated()
    {
        var inventory = ItemController.xui.PlayerInventory;
        var pouch = new List<ItemStack>();
        OcbStoragePouch.ReadContents(Pouch, pouch);
        ItemStack[] slots = inventory.GetBackpackItemStacks();
        for (int i = 0; i < slots.Length; i++)
        {
            if (inventory.Backpack.ItemGrid.IsSlotLocked(i)) continue;
            ItemStack slot = slots[i];
            var ic = slot?.itemValue?.ItemClass;
            if (ic == null) continue;
            if (!IsBagable(ic)) continue;
            slots[i] = ItemStack.Empty.Clone();
            if (!XUiM_PlayerInventory.TryStackItem(
                0, slot, pouch.ToArray()))
                    pouch.Add(slot);
        }
        string data = OcbStoragePouch.Encode(pouch);
        var updatedStack = Stack.Clone();
        updatedStack.itemValue.SetMetadata(
            OcbStoragePouch.PouchMetadataKey,
            data, TypeTag.String);
        inventory.SetBackpackItemStacks(slots);
        Controller.ItemStack = updatedStack;
    }

    // ####################################################################
    // ####################################################################

}