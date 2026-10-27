using System;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
#if SERVER_IS_11
using HarmonyLib;
#endif
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.MicroHID;
using InventorySystem.Items.Radio;
#endif
using MistakenLab.API.Enums;
using UnityEngine;

namespace MistakenLab.API.Features.Wrappers;

public class Item : IEquatable<Item>
{
    public Player Owner { get; }

    public int Serial { get; }

    public Enums.ItemType Type { get; }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    private float _cachedDurability;

    internal Item(Player owner, Inventory.SyncItemInfo syncItemInfo)
    {
        Owner = owner;
        Serial = syncItemInfo.uniq;
        Type = new Enums.ItemType(syncItemInfo.id);
        _cachedDurability = syncItemInfo.durability;
    }

    private bool TryGetSyncItem(out int index, out Inventory.SyncItemInfo itemInfo)
    {
        index = -1;
        itemInfo = default;

        if (Owner?.Inventory == null)
            return false;

        for (int i = 0; i < Owner.Inventory.items.Count; i++)
        {
            Inventory.SyncItemInfo current = Owner.Inventory.items[i];
            if (current.uniq == Serial)
            {
                index = i;
                itemInfo = current;
                return true;
            }
        }

        return false;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public ItemBase Base { get; }

    internal Item(Player owner, ItemBase itemBase)
    {
        Owner = owner;
        Base = itemBase;
        Serial = itemBase != null ? itemBase.ItemSerial : 0;
        Type = itemBase != null ? new Enums.ItemType(itemBase.ItemTypeId) : Enums.ItemType.None;
    }
#endif

    public float Durability
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (TryGetSyncItem(out _, out Inventory.SyncItemInfo info))
            {
                _cachedDurability = info.durability;
                return info.durability;
            }

            return _cachedDurability;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
                return firearm.Status.Ammo;
            if (Base is MicroHIDItem hid)
                return hid.RemainingEnergy * 100f;
            if (Base is RadioItem radio)
            {
#if SERVER_IS_11
                return Mathf.RoundToInt(AccessTools.FieldRefAccess<RadioItem, float>(radio, "_battery") * 100f);
#elif SERVER_IS_12 || SERVER_IS_13
                return radio.BatteryPercent;
#endif
            }

            return 0f;
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            _cachedDurability = value;
            if (TryGetSyncItem(out int index, out Inventory.SyncItemInfo info))
            {
                info.durability = value;
                Owner.Inventory.items[index] = info;
            }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
            {
                byte ammo = (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, byte.MaxValue);
                firearm.Status = new FirearmStatus(ammo, firearm.Status.Flags, firearm.Status.Attachments);
            }
            else if (Base is MicroHIDItem hid)
            {
                hid.RemainingEnergy = Mathf.Clamp01(value > 1f ? value / 100f : value);
            }
            else if (Base is RadioItem radio)
            {
#if SERVER_IS_11
                AccessTools.FieldRefAccess<RadioItem, float>(radio, "_battery") = Mathf.Clamp01(value > 1f ? value / 100f : value);
#elif SERVER_IS_12 || SERVER_IS_13
                radio.BatteryPercent = (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 100);
#endif
            }
#endif
        }
    }

    public bool IsHeld
    {
        get
        {
            if (Owner?.Inventory == null)
                return false;
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (Owner.Inventory.curItem != Type.Value)
                return false;

            if (Owner.Inventory.itemUniq == Serial)
                return true;

            for (int i = 0; i < Owner.Inventory.items.Count; i++)
            {
                if (Owner.Inventory.items[i].id == Type.Value)
                    return Owner.Inventory.items[i].uniq == Serial;
            }

            return false;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Serial != 0 && Owner.Inventory.CurItem.SerialNumber == (ushort)Serial;
#endif
        }
    }

    public bool IsKeycard => Type.IsKeycard;

    public bool IsWeapon => Type.IsWeapon;

    public bool IsMedical => Type.IsMedical;

    public bool IsScp => Type.IsScp;

    public bool IsArmor => Type.IsArmor;

    public bool IsThrowable => Type.IsThrowable;

    public bool IsAmmo => Type.IsAmmo;

    public void Equip()
    {
        if (Owner?.Inventory == null)
            return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        if (!TryGetSyncItem(out _, out Inventory.SyncItemInfo info))
            return;

        Owner.Inventory.NetworkitemUniq = Serial;
        Owner.Inventory.SetCurItem(info.id);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        Owner.Inventory.ServerSelectItem((ushort)Serial);
#endif
    }

    public bool Drop()
    {
        if (Owner?.Inventory == null)
            return false;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        if (!TryGetSyncItem(out int index, out Inventory.SyncItemInfo info))
            return false;

        Vector3 pos = Owner.GameObject.transform.position;
#if SERVER_IS_5
        Quaternion rot = Owner.Inventory.kamera != null ? Owner.Inventory.kamera.transform.rotation : Quaternion.identity;
        Owner.Inventory.SetPickup(info.id, info.durability, pos, rot);
#elif SERVER_IS_6 || SERVER_IS_7
        Quaternion rot = Owner.Inventory.camera != null ? Owner.Inventory.camera.transform.rotation : Quaternion.identity;
        Owner.Inventory.SetPickup(info.id, info.durability, pos, rot);
#elif SERVER_IS_8 || SERVER_IS_9
        Quaternion rot = Owner.Inventory.camera != null ? Owner.Inventory.camera.transform.rotation : Quaternion.identity;
        Owner.Inventory.SetPickup(info.id, info.durability, pos, rot, info.modSight, info.modBarrel, info.modOther);
#elif SERVER_IS_10
        Quaternion rot = Owner.Inventory.camera != null ? Owner.Inventory.camera.transform.rotation : Quaternion.identity;
        Owner.Inventory.SetPickup(info.id, info.durability, pos, rot, info.modSight, info.modBarrel, info.modOther, true);
#endif
        Owner.Inventory.items.RemoveAt(index);

        if (Owner.Inventory.curItem == info.id && !Owner.HasItem(Type))
            Owner.CurrentItemType = Enums.ItemType.None;

        return true;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return Owner.Inventory.ServerDropItem((ushort)Serial) != null;
#endif
    }

    public bool Destroy()
    {
        if (Owner?.Inventory == null)
            return false;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        if (!TryGetSyncItem(out int index, out Inventory.SyncItemInfo info))
            return false;

        Owner.Inventory.items.RemoveAt(index);

        if (Owner.Inventory.curItem == info.id && !Owner.HasItem(Type))
            Owner.CurrentItemType = Enums.ItemType.None;

        return true;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        ushort serial = (ushort)Serial;
        if (!Owner.Inventory.UserInventory.Items.ContainsKey(serial))
            return false;

        Owner.Inventory.ServerRemoveItem(serial, null);
        return true;
#endif
    }

    public bool Remove() => Destroy();

    public bool Equals(Item other)
    {
        if (ReferenceEquals(other, null))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return Serial == other.Serial && Owner?.GameObject == other.Owner?.GameObject;
    }

    public override bool Equals(object obj) => obj is Item other && Equals(other);

    public override int GetHashCode() => Serial.GetHashCode();

    public override string ToString() => $"{Type} (#{Serial})";
}
