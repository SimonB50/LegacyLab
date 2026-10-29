using System;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
#if SERVER_IS_11
using HarmonyLib;
#endif
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;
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

    public int Ammo
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return IsWeapon || IsAmmo ? Mathf.RoundToInt(Durability) : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
                return firearm.Status.Ammo;
            return 0;
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            Durability = Mathf.Max(0, value);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
            {
                byte ammo = (byte)Mathf.Clamp(value, 0, byte.MaxValue);
                FirearmStatusFlags flags = firearm.Status.Flags;
                if (ammo > 0)
                    flags |= FirearmStatusFlags.MagazineInserted;
                firearm.Status = new FirearmStatus(ammo, flags, firearm.Status.Attachments);
            }
#endif
        }
    }

    public int MaxAmmo
    {
        get
        {
            if (!IsWeapon)
                return 0;

#if SERVER_IS_5
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm?.weapons != null)
            {
                for (int i = 0; i < wm.weapons.Length; i++)
                {
                    if (wm.weapons[i].itemID == Type.Value)
                        return wm.weapons[i].magSize;
                }
            }

            return Owner?.Inventory?.availableItems != null && Type.Value >= 0 && Type.Value < Owner.Inventory.availableItems.Length
                ? Mathf.RoundToInt(Owner.Inventory.availableItems[Type.Value].durability)
                : 0;
#elif SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm?.weapons != null)
            {
                for (int i = 0; i < wm.weapons.Length; i++)
                {
                    if (wm.weapons[i].inventoryID == Type.Value)
                        return (int)wm.weapons[i].maxAmmo;
                }
            }

            return 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm && firearm.AmmoManagerModule != null)
                return firearm.AmmoManagerModule.MaxAmmo;
            return 0;
#endif
        }
    }

    public uint AttachmentsCode
    {
        get
        {
#if SERVER_IS_5
            return 0U;
#elif SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm == null)
                return 0U;
            return (uint)((wm.Networksync_sight & 0xFF) | ((wm.Networksync_barrel & 0xFF) << 8) | ((wm.Networksync_other & 0xFF) << 16));
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (!TryGetSyncItem(out _, out Inventory.SyncItemInfo info))
                return 0U;
            return (uint)((info.modSight & 0xFF) | ((info.modBarrel & 0xFF) << 8) | ((info.modOther & 0xFF) << 16));
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
                return firearm.GetCurrentAttachmentsCode();
            return 0U;
#endif
        }

        set
        {
#if SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm != null)
            {
                wm.Networksync_sight = (int)(value & 0xFF);
                wm.Networksync_barrel = (int)((value >> 8) & 0xFF);
                wm.Networksync_other = (int)((value >> 16) & 0xFF);
            }
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (TryGetSyncItem(out int index, out _))
            {
                Owner.Inventory.items.ModifyAttachments(
                    index,
                    (int)(value & 0xFF),
                    (int)((value >> 8) & 0xFF),
                    (int)((value >> 16) & 0xFF));
            }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
            {
                firearm.ApplyAttachmentsCode(value, true);
                FirearmStatusFlags flags = firearm.Status.Flags | FirearmStatusFlags.MagazineInserted;
                if (firearm.HasAdvantageFlag(AttachmentDescriptiveAdvantages.Flashlight))
                    flags |= FirearmStatusFlags.FlashlightEnabled;
                else
                    flags &= ~FirearmStatusFlags.FlashlightEnabled;

                byte maxAmmo = firearm.AmmoManagerModule != null ? firearm.AmmoManagerModule.MaxAmmo : firearm.Status.Ammo;
                byte ammo = firearm.Status.Ammo > maxAmmo ? maxAmmo : firearm.Status.Ammo;
                firearm.Status = new FirearmStatus(ammo, flags, firearm.GetCurrentAttachmentsCode());
            }
#endif
        }
    }

    public int SightAttachment
    {
        get
        {
#if SERVER_IS_5
            return 0;
#elif SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            return wm != null ? wm.Networksync_sight : 0;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return TryGetSyncItem(out _, out Inventory.SyncItemInfo info) ? info.modSight : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Base is Firearm firearm ? GetSlotAttachmentIndex(firearm, AttachmentSlot.Sight) : 0;
#endif
        }

        set
        {
#if SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm != null)
                wm.Networksync_sight = Mathf.Max(0, value);
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (TryGetSyncItem(out int index, out Inventory.SyncItemInfo info))
                Owner.Inventory.items.ModifyAttachments(index, Mathf.Max(0, value), info.modBarrel, info.modOther);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
                SetSlotAttachmentIndex(firearm, AttachmentSlot.Sight, value);
#endif
        }
    }

    public int BarrelAttachment
    {
        get
        {
#if SERVER_IS_5
            return 0;
#elif SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            return wm != null ? wm.Networksync_barrel : 0;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return TryGetSyncItem(out _, out Inventory.SyncItemInfo info) ? info.modBarrel : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Base is Firearm firearm ? GetSlotAttachmentIndex(firearm, AttachmentSlot.Barrel) : 0;
#endif
        }

        set
        {
#if SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm != null)
                wm.Networksync_barrel = Mathf.Max(0, value);
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (TryGetSyncItem(out int index, out Inventory.SyncItemInfo info))
                Owner.Inventory.items.ModifyAttachments(index, info.modSight, Mathf.Max(0, value), info.modOther);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
                SetSlotAttachmentIndex(firearm, AttachmentSlot.Barrel, value);
#endif
        }
    }

    public int OtherAttachment
    {
        get
        {
#if SERVER_IS_5
            return 0;
#elif SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            return wm != null ? wm.Networksync_other : 0;
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            return TryGetSyncItem(out _, out Inventory.SyncItemInfo info) ? info.modOther : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
            {
                int sideIdx = GetSlotAttachmentIndex(firearm, AttachmentSlot.SideRail);
                return sideIdx >= 0 ? sideIdx : Mathf.Max(0, GetSlotAttachmentIndex(firearm, AttachmentSlot.BottomRail));
            }

            return 0;
#endif
        }

        set
        {
#if SERVER_IS_6 || SERVER_IS_7
            WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
            if (wm != null)
                wm.Networksync_other = Mathf.Max(0, value);
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            if (TryGetSyncItem(out int index, out Inventory.SyncItemInfo info))
                Owner.Inventory.items.ModifyAttachments(index, info.modSight, info.modBarrel, Mathf.Max(0, value));
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is Firearm firearm)
            {
                if (!SetSlotAttachmentIndex(firearm, AttachmentSlot.SideRail, value))
                    SetSlotAttachmentIndex(firearm, AttachmentSlot.BottomRail, value);
            }
#endif
        }
    }

    public void SetAttachments(uint attachmentsCode) => AttachmentsCode = attachmentsCode;

    public void SetAttachments(int sight, int barrel, int other)
    {
#if SERVER_IS_6 || SERVER_IS_7
        WeaponManager wm = Owner?.GameObject != null ? Owner.GameObject.GetComponent<WeaponManager>() : null;
        if (wm != null)
        {
            wm.Networksync_sight = Mathf.Max(0, sight);
            wm.Networksync_barrel = Mathf.Max(0, barrel);
            wm.Networksync_other = Mathf.Max(0, other);
        }
#elif SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        if (TryGetSyncItem(out int index, out _))
            Owner.Inventory.items.ModifyAttachments(index, Mathf.Max(0, sight), Mathf.Max(0, barrel), Mathf.Max(0, other));
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        if (Base is Firearm firearm)
        {
            SetSlotAttachmentIndex(firearm, AttachmentSlot.Sight, sight);
            SetSlotAttachmentIndex(firearm, AttachmentSlot.Barrel, barrel);
            if (!SetSlotAttachmentIndex(firearm, AttachmentSlot.SideRail, other))
                SetSlotAttachmentIndex(firearm, AttachmentSlot.BottomRail, other);
        }
#endif
    }

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    internal static int GetSlotAttachmentIndex(Firearm firearm, AttachmentSlot slot)
    {
        if (firearm?.Attachments == null)
            return -1;

        int slotIndex = 0;
        for (int i = 0; i < firearm.Attachments.Length; i++)
        {
            if (firearm.Attachments[i].Slot != slot)
                continue;

            if (firearm.Attachments[i].IsEnabled)
                return slotIndex;

            slotIndex++;
        }

        return slotIndex > 0 ? 0 : -1;
    }

    internal static bool SetSlotAttachmentIndex(Firearm firearm, AttachmentSlot slot, int targetSlotIndex)
    {
        if (firearm?.Attachments == null)
            return false;

        int countInSlot = 0;
        for (int i = 0; i < firearm.Attachments.Length; i++)
        {
            if (firearm.Attachments[i].Slot == slot)
                countInSlot++;
        }

        if (countInSlot == 0)
            return false;

        int clampedIndex = Mathf.Clamp(targetSlotIndex, 0, countInSlot - 1);
        int currentInSlot = 0;
        uint bit = 1U;
        uint code = firearm.GetCurrentAttachmentsCode();

        for (int i = 0; i < firearm.Attachments.Length; i++)
        {
            if (firearm.Attachments[i].Slot == slot)
            {
                if (currentInSlot == clampedIndex)
                    code |= bit;
                else
                    code &= ~bit;

                currentInSlot++;
            }

            bit *= 2U;
        }

        firearm.ApplyAttachmentsCode(code, true);
        FirearmStatusFlags flags = firearm.Status.Flags | FirearmStatusFlags.MagazineInserted;
        if (firearm.HasAdvantageFlag(AttachmentDescriptiveAdvantages.Flashlight))
            flags |= FirearmStatusFlags.FlashlightEnabled;
        else
            flags &= ~FirearmStatusFlags.FlashlightEnabled;

        byte maxAmmo = firearm.AmmoManagerModule != null ? firearm.AmmoManagerModule.MaxAmmo : firearm.Status.Ammo;
        byte ammo = firearm.Status.Ammo > maxAmmo ? maxAmmo : firearm.Status.Ammo;
        firearm.Status = new FirearmStatus(ammo, flags, firearm.GetCurrentAttachmentsCode());
        return true;
    }
#endif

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
        Owner.SelectInventoryItem((ushort)Serial);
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
