using HarmonyLib;
using System.Collections.Generic;
using static TypedMetadataValue;

public class ItemActionEntryLoadPouch : BaseItemActionEntry
{

    // ####################################################################
    // ####################################################################

    readonly XUiC_ItemStack Controller;
    private readonly ItemValue Pouch;
    private readonly ItemStack Stack;

    // ####################################################################
    // ####################################################################

    public ItemActionEntryLoadPouch(XUiC_ItemStack controller, ItemStack stack, ItemValue pouch) :
        base(controller, "lblContextActionLoadPouch", "ui_game_symbol_pouch_out", GamepadShortCut.DPadRight)
    {
        Stack = stack;
        Pouch = pouch;
        Controller = controller;
    }

    // ####################################################################
    // ####################################################################

    public override void OnActivated()
    {
        var pouch = new List<ItemStack>();
        OcbStoragePouch.ReadContents(Pouch, pouch);
        HideCollectedItems = true;
        try
        {
            for (int i = 0; i < pouch.Count; i++)
            {
                if (!Controller.xui.PlayerInventory.AddItem(pouch[i], false))
                    Controller.xui.PlayerInventory.DropItem(pouch[i]);
            }
        }
        finally
        {
            HideCollectedItems = false;
        }
        pouch.Clear();
        var updatedStack = Stack.Clone();
        updatedStack.itemValue.SetMetadata(
            OcbStoragePouch.PouchMetadataKey,
            OcbStoragePouch.Encode(pouch), TypeTag.String);
        Controller.ItemStack = updatedStack;
    }

    // ####################################################################
    // Patch sidebar item counter to just count up and down
    // Otherwise re-seeding can get pretty weird
    // ####################################################################

    static bool HideCollectedItems = false;

    [HarmonyPatch(typeof(XUiC_CollectedItemList), nameof(XUiC_CollectedItemList.AddItemStack))]
    static class CollectedItemListAddItemStackPatch
    {
        static bool Prefix() => !HideCollectedItems;
    }

    // ####################################################################
    // ####################################################################

}