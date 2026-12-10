using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

#if SERVER_GE_11
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;

using PlayerStatsSystem;
#endif

using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

public partial class Player
{
    /// <summary>
    /// Gets the player who handcuffed this player, or <see langword="null"/> if they are free, the cuffer left, or an
    /// admin cuffed them (see <see cref="IsCuffed"/>).
    /// </summary>
    public Player Cuffer
    {
        get
        {
            if (GameObject == null)
                return null;

#if SERVER_LE_8
            foreach (Player player in List)
            {
                Handcuffs handcuffs = player.HandcuffsComponent;
                if (handcuffs != null && handcuffs.cuffTarget == GameObject)
                    return player;
            }

            return null;
#elif SERVER_LE_10
            Handcuffs handcuffs = HandcuffsComponent;
            return handcuffs != null && handcuffs.CufferId > 0 ? Get(handcuffs.CufferId) : null;
#else
            if (NetworkIdentity == null)
                return null;

            foreach (InventorySystem.Disarming.DisarmedPlayers.DisarmedEntry entry in InventorySystem.Disarming.DisarmedPlayers.Entries)
            {
                if (entry.DisarmedPlayer == NetworkIdentity.netId)
                    return ReferenceHub.TryGetHubNetID(entry.Disarmer, out ReferenceHub cuffer) ? Get(cuffer) : null;
            }

            return null;
#endif
        }
    }

    /// <summary>
    /// Gets a value indicating whether this player is handcuffed, including admin cuffs without a cuffer
    /// (v10 <c>ForceCuff</c>, v11+ RA <c>disarm</c>).
    /// </summary>
    public bool IsCuffed
    {
        get
        {
            if (GameObject == null)
                return false;

#if SERVER_LE_8
            return Cuffer != null;
#elif SERVER_IS_9
            Handcuffs handcuffs = HandcuffsComponent;
            return handcuffs != null && handcuffs.CufferId > 0;
#elif SERVER_IS_10
            Handcuffs handcuffs = HandcuffsComponent;
            return handcuffs != null && (handcuffs.CufferId > 0 || handcuffs.ForceCuff);
#else
            return ReferenceHub != null && InventorySystem.Disarming.DisarmedPlayers.IsDisarmed(ReferenceHub.inventory);
#endif
        }
    }

    public List<Item> Items
    {
        get
        {
            List<Item> result = new();
            if (Inventory == null)
                return result;

#if SERVER_LE_10
            for (int i = 0; i < Inventory.items.Count; i++)
                result.Add(new Item(this, Inventory.items[i]));
#elif SERVER_GE_11
            foreach (ItemBase itemBase in Inventory.UserInventory.Items.Values)
            {
                if (itemBase != null)
                    result.Add(new Item(this, itemBase));
            }
#endif
            return result;
        }
    }

    public int ItemCount =>
#if SERVER_LE_10
        Inventory != null ? Inventory.items.Count : 0;
#elif SERVER_GE_11
        Inventory != null ? Inventory.UserInventory.Items.Count : 0;
#endif

    public bool IsInventoryFull => ItemCount >= 8;

    public Item CurrentItem
    {
        get
        {
            if (Inventory == null)
                return null;

#if SERVER_LE_10
            if (Inventory.curItem == Enums.ItemType.None.Value)
                return null;

            for (int i = 0; i < Inventory.items.Count; i++)
            {
                if (Inventory.items[i].uniq == Inventory.itemUniq && Inventory.items[i].id == Inventory.curItem)
                    return new Item(this, Inventory.items[i]);
            }

            for (int i = 0; i < Inventory.items.Count; i++)
            {
                if (Inventory.items[i].id == Inventory.curItem)
                    return new Item(this, Inventory.items[i]);
            }

            return null;
#elif SERVER_GE_11
            ushort serial = Inventory.CurItem.SerialNumber;
            if (serial == 0)
                return null;

            return Inventory.UserInventory.Items.TryGetValue(serial, out ItemBase itemBase) && itemBase != null
                ? new Item(this, itemBase)
                : null;
#endif
        }

        set
        {
            if (value == null)
                CurrentItemType = Enums.ItemType.None;
            else
                value.Equip();
        }
    }

    public Enums.ItemType CurrentItemType
    {
        get
        {
            if (Inventory == null)
                return Enums.ItemType.None;

#if SERVER_LE_10
            return Enums.ItemType.Of(Inventory.curItem);
#elif SERVER_GE_11
            return Enums.ItemType.Of(Inventory.GetSelectedItemType());
#endif
        }

        set
        {
            if (Inventory == null)
                return;

            if (value == null || value == Enums.ItemType.None)
            {
#if SERVER_LE_10
                Inventory.SetCurItem(Enums.ItemType.None.Value);
#elif SERVER_GE_11
                Inventory.ServerSelectItem(0);
#endif
                return;
            }

#if SERVER_LE_10
            for (int i = 0; i < Inventory.items.Count; i++)
            {
                if (Inventory.items[i].id == value.Value)
                {
                    Inventory.NetworkitemUniq = Inventory.items[i].uniq;
                    Inventory.SetCurItem(value.Value);
                    return;
                }
            }
#elif SERVER_GE_11
            foreach (ItemBase itemBase in Inventory.UserInventory.Items.Values)
            {
                if (itemBase != null && itemBase.ItemTypeId == value.Value)
                {
                    SelectInventoryItem(itemBase.ItemSerial);
                    return;
                }
            }
#endif
        }
    }

#if SERVER_GE_11
    internal void SelectInventoryItem(ushort serial)
    {
        if (Inventory == null)
            return;

        if (serial != 0 && Inventory.SendItemsNextFrame)
        {
            Inventory.StartCoroutine(DelayedSelectInventoryItem(Inventory, serial));
            return;
        }

        Inventory.ServerSelectItem(serial);
    }

    private static System.Collections.IEnumerator DelayedSelectInventoryItem(Inventory inventory, ushort serial)
    {
        yield return null;
        yield return null;

        if (inventory != null)
            inventory.ServerSelectItem(serial);
    }
#endif

#if SERVER_GE_11
    /// <summary>
    /// Drops all items and ammo from the player's inventory.
    /// </summary>
    public void DropEverything()
    {
        Inventory.ServerDropEverything();
    }
#endif

    public Item AddItem(Enums.ItemType itemType)
    {
        if (Inventory == null || itemType == null || itemType == Enums.ItemType.None)
            return null;

#if SERVER_LE_8
        int id = itemType.Value;
        if (id < 0 || Inventory.availableItems == null || id >= Inventory.availableItems.Length)
            return null;

        int beforeCount = Inventory.items.Count;
        Inventory.AddNewItem(id);
        if (Inventory.items.Count > beforeCount)
            return new Item(this, Inventory.items[Inventory.items.Count - 1]);
        return null;
#elif SERVER_GE_9 && SERVER_LE_10
        global::ItemType id = itemType.Value;
        if (id < global::ItemType.KeycardJanitor || Inventory.GetItemByID(id) == null)
            return null;

        int beforeCount = Inventory.items.Count;
        Inventory.AddNewItem(id);
        if (Inventory.items.Count > beforeCount)
            return new Item(this, Inventory.items[Inventory.items.Count - 1]);
        return null;
#elif SERVER_GE_14
        if (!InventoryItemLoader.AvailableItems.ContainsKey(itemType.Value))
            return null;

        // AdminCommand: the game inserts a full magazine itself (MagazineModule.OnAdded).
        ItemBase added = Inventory.ServerAddItem(itemType.Value, ItemAddReason.AdminCommand);
        if (added is Firearm firearm)
        {
            uint code = 0U;
            if (ReferenceHub != null &&
                AttachmentsServerHandler.PlayerPreferences.TryGetValue(ReferenceHub, out Dictionary<global::ItemType, uint> prefs) &&
                prefs.TryGetValue(added.ItemTypeId, out uint prefCode))
            {
                code = prefCode;
            }

            FirearmModules.SetAttachments(firearm, firearm.ValidateAttachmentsCode(code));
            FirearmModules.SetAmmo(firearm, FirearmModules.GetMaxAmmo(firearm));
        }

        return added != null ? new Item(this, added) : null;
#elif SERVER_GE_11
        if (!InventoryItemLoader.AvailableItems.ContainsKey(itemType.Value))
            return null;

        ItemBase added = Inventory.ServerAddItem(itemType.Value);
        if (added is Firearm firearm)
        {
            if (ReferenceHub != null &&
                AttachmentsServerHandler.PlayerPreferences.TryGetValue(ReferenceHub, out Dictionary<global::ItemType, uint> prefs) &&
                prefs.TryGetValue(added.ItemTypeId, out uint prefCode))
            {
                firearm.ApplyAttachmentsCode(prefCode, true);
            }
            else
            {
                firearm.ApplyAttachmentsCode(0U, true);
            }

            FirearmStatusFlags flags = FirearmStatusFlags.MagazineInserted;
            if (firearm.HasAdvantageFlag(AttachmentDescriptiveAdvantages.Flashlight))
                flags |= FirearmStatusFlags.FlashlightEnabled;

            firearm.Status = new FirearmStatus(firearm.AmmoManagerModule.MaxAmmo, flags, firearm.GetCurrentAttachmentsCode());
        }

        return added != null ? new Item(this, added) : null;
#endif
    }

    public Item AddItem(Enums.ItemType itemType, int ammo)
    {
        Item item = AddItem(itemType);
        if (item != null && ammo >= 0)
            item.Ammo = ammo;
        return item;
    }

    public Item AddItem(Enums.ItemType itemType, int ammo, uint attachmentsCode)
    {
        Item item = AddItem(itemType);
        if (item != null)
        {
            item.SetAttachments(attachmentsCode);
            item.Ammo = ammo >= 0 ? ammo : item.MaxAmmo;
        }

        return item;
    }

    public Item AddItem(Enums.ItemType itemType, int ammo, int sight, int barrel, int other)
    {
        Item item = AddItem(itemType);
        if (item != null)
        {
            item.SetAttachments(sight, barrel, other);
            item.Ammo = ammo >= 0 ? ammo : item.MaxAmmo;
        }

        return item;
    }

    public List<Item> AddItems(IEnumerable<Enums.ItemType> itemTypes)
    {
        List<Item> added = new();
        if (itemTypes == null)
            return added;

        foreach (Enums.ItemType itemType in itemTypes)
        {
            Item item = AddItem(itemType);
            if (item != null)
                added.Add(item);
        }

        return added;
    }

    public List<Item> AddItems(params Enums.ItemType[] itemTypes) => AddItems((IEnumerable<Enums.ItemType>)itemTypes);

    public bool RemoveItem(Item item) => item != null && item.Owner?.GameObject == GameObject && item.Destroy();

    public int RemoveItem(Enums.ItemType itemType, int count = 1)
    {
        if (Inventory == null || itemType == null || itemType == Enums.ItemType.None || count <= 0)
            return 0;

        int removed = 0;
        List<Item> currentItems = Items;
        for (int i = 0; i < currentItems.Count && removed < count; i++)
        {
            if (currentItems[i].Type == itemType && currentItems[i].Destroy())
                removed++;
        }

        return removed;
    }

    public bool HasItem(Enums.ItemType itemType) => CountItem(itemType) > 0;

    public int CountItem(Enums.ItemType itemType)
    {
        if (Inventory == null || itemType == null || itemType == Enums.ItemType.None)
            return 0;

        int count = 0;
#if SERVER_LE_10
        for (int i = 0; i < Inventory.items.Count; i++)
        {
            if (Inventory.items[i].id == itemType.Value)
                count++;
        }
#elif SERVER_GE_11
        foreach (ItemBase itemBase in Inventory.UserInventory.Items.Values)
        {
            if (itemBase != null && itemBase.ItemTypeId == itemType.Value)
                count++;
        }
#endif
        return count;
    }

    public void ClearInventory(bool clearAmmo = true)
    {
        if (Inventory == null)
            return;

#if SERVER_LE_10
        Inventory.items.Clear();
        CurrentItemType = Enums.ItemType.None;
#elif SERVER_GE_11
        ushort[] serials = Inventory.UserInventory.Items.Keys.ToArray();
        for (int i = 0; i < serials.Length; i++)
            Inventory.ServerRemoveItem(serials[i], null);
#endif
        if (clearAmmo)
            ClearAmmo();
    }

    public void ResetInventory(IEnumerable<Enums.ItemType> newItems, bool clearAmmo = true)
    {
        ClearInventory(clearAmmo);
        if (newItems != null)
            AddItems(newItems);
    }

    public bool DropHeldItem() => CurrentItem != null && CurrentItem.Drop();

    public Pickup SpawnPickup(Enums.ItemType itemType, float? durability = null) => Pickup.CreateAndSpawn(itemType, this, durability);

    public Pickup SpawnPickup(Enums.ItemType itemType, int ammo, uint attachmentsCode) =>
        Pickup.CreateAndSpawn(itemType, this, ammo, attachmentsCode);

    public Pickup SpawnPickup(Enums.ItemType itemType, int ammo, int sight, int barrel, int other) =>
        Pickup.CreateAndSpawn(itemType, this, ammo, sight, barrel, other);

    public Pickup SpawnPickup(Enums.ItemType itemType, Vector3 scale, float? durability = null) =>
        Pickup.CreateAndSpawn(itemType, this, durability, scale);

    public Pickup SpawnPickup(Enums.ItemType itemType, float scaleX, float scaleY, float scaleZ, float? durability = null) =>
        Pickup.CreateAndSpawn(itemType, this, durability, new Vector3(scaleX, scaleY, scaleZ));

    public void DropAllItems()
    {
        if (Inventory == null)
            return;

#if SERVER_LE_10
        Inventory.ServerDropAll();
#elif SERVER_GE_11
        Inventory.ServerDropEverything();
#endif
    }

#if SERVER_LE_10
    private int GetLegacyAmmoBoxIndex(Enums.ItemType ammoType)
    {
        if (ammoType == null)
            return -1;

        int id = ammoType.ToInt();
        if (AmmoBox?.types != null)
        {
            for (int i = 0; i < AmmoBox.types.Length; i++)
            {
                if ((int)AmmoBox.types[i].inventoryID == id)
                    return i;
            }
        }

        return id switch
        {
            22 => 0,
            28 => 1,
            29 => 2,
            _ => -1,
        };
    }
#endif

    public int GetAmmo(Enums.ItemType ammoType)
    {
        if (ammoType == null || !ammoType.IsAmmo)
            return 0;

#if SERVER_LE_9
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        return idx >= 0 && AmmoBox != null ? AmmoBox.GetAmmo(idx) : 0;
#elif SERVER_IS_10
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        return idx >= 0 && AmmoBox != null ? (int)AmmoBox[idx] : 0;
#elif SERVER_GE_11
        return Inventory != null ? Inventory.GetCurAmmo(ammoType.Value) : 0;
#endif
    }

    public void SetAmmo(Enums.ItemType ammoType, int amount)
    {
        if (ammoType == null || !ammoType.IsAmmo)
            return;

        amount = Mathf.Max(0, amount);
#if SERVER_LE_9
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        if (idx < 0 || AmmoBox == null)
            return;

        int a0 = idx == 0 ? amount : AmmoBox.GetAmmo(0);
        int a1 = idx == 1 ? amount : AmmoBox.GetAmmo(1);
        int a2 = idx == 2 ? amount : AmmoBox.GetAmmo(2);
        AmmoBox.Networkamount = a0 + ":" + a1 + ":" + a2;
#elif SERVER_IS_10
        int idx = GetLegacyAmmoBoxIndex(ammoType);
        if (idx < 0 || AmmoBox == null)
            return;

        AmmoBox[idx] = (uint)amount;
#elif SERVER_GE_11
        Inventory?.ServerSetAmmo(ammoType.Value, amount);
#endif
    }

    public void AddAmmo(Enums.ItemType ammoType, int amount) => SetAmmo(ammoType, GetAmmo(ammoType) + amount);

    public void ClearAmmo()
    {
#if SERVER_LE_9
        if (AmmoBox != null)
            AmmoBox.Networkamount = "0:0:0";
#elif SERVER_IS_10
        AmmoBox?.Clear();
#elif SERVER_GE_11
        if (Inventory == null)
            return;

        Inventory.UserInventory.ReserveAmmo.Clear();
        Inventory.SendAmmoNextFrame = true;
#endif
    }
}
