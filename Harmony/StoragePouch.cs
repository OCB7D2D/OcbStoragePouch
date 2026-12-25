using HarmonyLib;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

public class OcbStoragePouch : IModApi
{
    // ####################################################################
    // ####################################################################

    public const string PouchMetadataKey = "ocb-pouch";
    public const int PouchFormatVersion = 1;

    public static void ReadContents(ItemValue pouch, List<ItemStack> contents)
    {
        if (pouch.HasMetadata(PouchMetadataKey))
            Decode(pouch.GetMetadata(PouchMetadataKey), contents);
    }

    public static void Decode(object inv, List<ItemStack> contents)
    {
        byte[] data = Convert.FromBase64String((string)inv);
        using (var stream = new MemoryStream(data))
        using (var reader = MemoryPools.poolBinaryReader.AllocSync(false))
        {
            reader.SetBaseStream(stream);
            byte version = reader.ReadByte();
            if (version != PouchFormatVersion)
                throw new FormatException($"Unsupported pouch format version: {version}");
            while (stream.Position < stream.Length)
            {
                int count = reader.Read7BitEncodedInt();
                var item = new ItemValue();
                item.Read(reader);
                contents.Add(new ItemStack(item, count));
            }
        }
    }

    public static string Encode(List<ItemStack> contents)
    {
        using (var stream = new MemoryStream())
        using (var writer = MemoryPools.poolBinaryWriter.AllocSync(false))
        {
            writer.SetBaseStream(stream);
            writer.Write((byte)PouchFormatVersion);
            foreach (ItemStack stack in contents)
            {
                writer.Write7BitEncodedInt(stack.count);
                stack.itemValue.Write(writer);
            }
            return Convert.ToBase64String(stream.ToArray());
        }
    }

    // ####################################################################
    // ####################################################################

    public void InitMod(Mod mod)
    {
        // if (GameManager.IsDedicatedServer) return;
        Log.Out("[OcbStoragePouch] Initializing Harmony patches");
        Harmony harmony = new Harmony(GetType().ToString());
        harmony.PatchAll(Assembly.GetExecutingAssembly());
    }

    // ####################################################################
    // ####################################################################

    // Patch to add pin option into action list
    [HarmonyPatch(typeof(XUiC_ItemActionList), nameof(XUiC_ItemActionList.SetCraftingActionList))]
    public class XUiC_ItemActionList_SetCraftingActionList
    {
        static void Postfix(XUiC_ItemActionList __instance,
            XUiController itemController)
        {
            if (itemController is XUiC_ItemStack stackController)
            {
                ItemStack itemStack1 = stackController?.ItemStack;
                ItemValue itemValue1 = itemStack1?.itemValue;
                ItemClass itemClass = itemValue1?.ItemClass;
                if (itemClass?.Properties?.Contains("StoragePouch") != true) return;
                __instance.AddActionListEntry(new ItemActionEntryStorePouch(
                    stackController, itemStack1, itemValue1));
                __instance.AddActionListEntry(new ItemActionEntryLoadPouch(
                    stackController, itemStack1, itemValue1));
                // Remove scrap option to avoid unfortunate mishaps
                __instance.itemActionEntries.RemoveAll(x => x is ItemActionEntryScrap);
            }
        }
    }

    // ####################################################################
    // ####################################################################

}
