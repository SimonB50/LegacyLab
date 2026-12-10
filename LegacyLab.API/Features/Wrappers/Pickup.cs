using System;
using System.Collections.Generic;

#if SERVER_GE_11
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Ammo;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.MicroHID;
using InventorySystem.Items.Pickups;
using InventorySystem.Items.Radio;
#endif
using LegacyLab.API.Enums;
using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#elif SERVER_GE_9
using Mirror;
#endif

namespace LegacyLab.API.Features.Wrappers;

public class Pickup : IEquatable<Pickup>
{
#if SERVER_LE_10
    public global::Pickup Base { get; }

    internal Pickup(global::Pickup pickup)
    {
        Base = pickup;
    }
#elif SERVER_GE_11
    public ItemPickupBase Base { get; }

    internal Pickup(ItemPickupBase pickup)
    {
        Base = pickup;
    }
#endif

    public GameObject GameObject => Base != null ? Base.gameObject : null;

    public NetworkIdentity NetworkIdentity => Base != null ? Base.GetComponent<NetworkIdentity>() : null;

    public int Serial =>
#if SERVER_LE_10
        Base != null ? Base.GetInstanceID() : 0;
#elif SERVER_GE_11
        Base != null ? Base.Info.Serial : 0;
#endif

    public Enums.ItemType Type
    {
        get
        {
            if (Base == null)
                return Enums.ItemType.None;

#if SERVER_LE_8
            return Enums.ItemType.Of(Base.info.itemId);
#elif SERVER_GE_9 && SERVER_LE_10
            return Enums.ItemType.Of(Base.ItemId);
#elif SERVER_GE_11
            return Enums.ItemType.Of(Base.Info.ItemId);
#endif
        }

        set
        {
            if (Base == null || value == null)
                return;

#if SERVER_LE_8
            global::Pickup.PickupInfo info = Base.info;
            info.itemId = value.Value;
            Base.Networkinfo = info;
#elif SERVER_GE_9 && SERVER_LE_10
            Base.ItemId = value.Value;
#elif SERVER_GE_11
            PickupSyncInfo info = Base.Info;
            info.ItemId = value.Value;
            Base.NetworkInfo = info;
#endif
        }
    }

    public float Durability
    {
        get
        {
            if (Base == null)
                return 0f;

#if SERVER_LE_9
            return Base.info.durability;
#elif SERVER_IS_10
            return Base.durability;
#elif SERVER_GE_11
#if SERVER_GE_14
            if (Base is FirearmPickup firearmPickup)
                return FirearmModules.GetPickupAmmo(firearmPickup);
            if (Base is AmmoPickup ammoPickup)
                return ammoPickup.SavedAmmo;
            if (Base is MicroHIDPickup)
                return FirearmModules.GetMicroHidEnergy(Base.Info.Serial) * 100f;
#else
            if (Base is FirearmPickup firearmPickup)
                return firearmPickup.Status.Ammo;
            if (Base is AmmoPickup ammoPickup)
                return ammoPickup.SavedAmmo;
            if (Base is MicroHIDPickup hidPickup)
                return hidPickup.Energy * 100f;
#endif
            if (Base is RadioPickup radioPickup)
                return radioPickup.SavedBattery * 100f;

            return 0f;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_LE_9
            global::Pickup.PickupInfo info = Base.info;
            info.durability = value;
            Base.Networkinfo = info;
#elif SERVER_IS_10
            Base.Networkdurability = value;
#elif SERVER_GE_14
            if (Base is FirearmPickup firearmPickup)
            {
                FirearmModules.SetPickupAmmo(firearmPickup, Mathf.RoundToInt(value));
            }
            else if (Base is AmmoPickup ammoPickup)
            {
                ammoPickup.NetworkSavedAmmo = (ushort)Mathf.Clamp(Mathf.RoundToInt(value), 0, ushort.MaxValue);
            }
            else if (Base is MicroHIDPickup)
            {
                FirearmModules.SetMicroHidEnergy(Base.Info.Serial, Mathf.Clamp01(value > 1f ? value / 100f : value));
            }
            else if (Base is RadioPickup radioPickup)
            {
                radioPickup.SavedBattery = Mathf.Clamp01(value > 1f ? value / 100f : value);
            }
#elif SERVER_GE_11
            if (Base is FirearmPickup firearmPickup)
            {
                byte ammo = (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, byte.MaxValue);
                firearmPickup.NetworkStatus = new FirearmStatus(ammo, firearmPickup.Status.Flags, firearmPickup.Status.Attachments);
            }
            else if (Base is AmmoPickup ammoPickup)
            {
                ammoPickup.NetworkSavedAmmo = (ushort)Mathf.Clamp(Mathf.RoundToInt(value), 0, ushort.MaxValue);
            }
            else if (Base is MicroHIDPickup hidPickup)
            {
                hidPickup.NetworkEnergy = Mathf.Clamp01(value > 1f ? value / 100f : value);
            }
            else if (Base is RadioPickup radioPickup)
            {
                radioPickup.SavedBattery = Mathf.Clamp01(value > 1f ? value / 100f : value);
            }
#endif
        }
    }

    public int Ammo
    {
        get
        {
            if (Base == null)
                return 0;

#if SERVER_LE_10
            return Type.IsWeapon || Type.IsAmmo ? Mathf.RoundToInt(Durability) : 0;
#elif SERVER_GE_14
            if (Base is FirearmPickup firearmPickup)
                return FirearmModules.GetPickupAmmo(firearmPickup);
            if (Base is AmmoPickup ammoPickup)
                return ammoPickup.SavedAmmo;
            return 0;
#elif SERVER_GE_11
            if (Base is FirearmPickup firearmPickup)
                return firearmPickup.Status.Ammo;
            if (Base is AmmoPickup ammoPickup)
                return ammoPickup.SavedAmmo;
            return 0;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_LE_10
            Durability = Mathf.Max(0, value);
#elif SERVER_GE_14
            if (Base is FirearmPickup firearmPickup)
            {
                FirearmModules.SetPickupAmmo(firearmPickup, value);
            }
            else if (Base is AmmoPickup ammoPickup)
            {
                ammoPickup.NetworkSavedAmmo = (ushort)Mathf.Clamp(value, 0, ushort.MaxValue);
            }
#elif SERVER_GE_11
            if (Base is FirearmPickup firearmPickup)
            {
                byte ammo = (byte)Mathf.Clamp(value, 0, byte.MaxValue);
                FirearmStatusFlags flags = firearmPickup.Status.Flags;
                if (ammo > 0)
                    flags |= FirearmStatusFlags.MagazineInserted;
                firearmPickup.NetworkStatus = new FirearmStatus(ammo, flags, firearmPickup.Status.Attachments);
            }
            else if (Base is AmmoPickup ammoPickup)
            {
                ammoPickup.NetworkSavedAmmo = (ushort)Mathf.Clamp(value, 0, ushort.MaxValue);
            }
#endif
        }
    }

    public int MaxAmmo
    {
        get
        {
            if (Base == null || !Type.IsWeapon)
                return 0;

#if SERVER_IS_5
            Inventory hostInv = global::Pickup.inv != null
                ? global::Pickup.inv
                : (PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<Inventory>() : null);
            WeaponManager wm = hostInv != null ? hostInv.GetComponent<WeaponManager>() : null;
            if (wm?.weapons != null)
            {
                for (int i = 0; i < wm.weapons.Length; i++)
                {
                    if (wm.weapons[i].itemID == Type.Value)
                        return wm.weapons[i].magSize;
                }
            }

            return hostInv?.availableItems != null && Type.Value >= 0 && Type.Value < hostInv.availableItems.Length
                ? Mathf.RoundToInt(hostInv.availableItems[Type.Value].durability)
                : 0;
#elif SERVER_GE_6 && SERVER_LE_8
            Inventory hostInv = global::Pickup.inv != null
                ? global::Pickup.inv
                : (PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<Inventory>() : null);
            WeaponManager wm = hostInv != null ? hostInv.GetComponent<WeaponManager>() : null;
            if (wm?.weapons != null)
            {
                for (int i = 0; i < wm.weapons.Length; i++)
                {
                    if (wm.weapons[i].inventoryID == Type.Value)
                        return wm.weapons[i].maxAmmo;
                }
            }

            return 0;
#elif SERVER_IS_9
            Inventory hostInv = global::Pickup.Inv != null
                ? global::Pickup.Inv
                : (PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<Inventory>() : null);
            WeaponManager wm = hostInv != null ? hostInv.GetComponent<WeaponManager>() : null;
            if (wm?.weapons != null)
            {
                for (int i = 0; i < wm.weapons.Length; i++)
                {
                    if (wm.weapons[i].inventoryID == Type.Value)
                        return wm.weapons[i].maxAmmo;
                }
            }

            return 0;
#elif SERVER_IS_10
            Inventory hostInv = global::Pickup.Inv != null
                ? global::Pickup.Inv
                : (ReferenceHub.HostHub != null ? ReferenceHub.HostHub.inventory : null);
            WeaponManager wm = hostInv != null ? hostInv.GetComponent<WeaponManager>() : null;
            if (wm?.weapons != null)
            {
                for (int i = 0; i < wm.weapons.Length; i++)
                {
                    if (wm.weapons[i].inventoryID == Type.Value)
                        return (int)wm.weapons[i].maxAmmo;
                }
            }

            return 0;
#elif SERVER_GE_14
            return FirearmModules.GetMaxAmmo(Type.Value);
#elif SERVER_GE_11
            if (InventoryItemLoader.AvailableItems.TryGetValue(Type.Value, out ItemBase itemTemplate) &&
                itemTemplate is Firearm firearmTemplate &&
                firearmTemplate.AmmoManagerModule != null)
            {
                return firearmTemplate.AmmoManagerModule.MaxAmmo;
            }

            return 0;
#endif
        }
    }

    public uint AttachmentsCode
    {
        get
        {
            if (Base == null)
                return 0U;

#if SERVER_LE_7
            return 0U;
#elif SERVER_GE_8 && SERVER_LE_9
            int[] mods = Base.info.weaponMods;
            if (mods == null || mods.Length < 3)
                return 0U;
            return (uint)((mods[0] & 0xFF) | ((mods[1] & 0xFF) << 8) | ((mods[2] & 0xFF) << 16));
#elif SERVER_IS_10
            global::Pickup.WeaponModifiers mods = Base.weaponMods;
            return (uint)((mods.Sight & 0xFF) | ((mods.Barrel & 0xFF) << 8) | ((mods.Other & 0xFF) << 16));
#elif SERVER_GE_14
            return Base is FirearmPickup firearmPickup ? FirearmModules.GetPickupAttachments(firearmPickup) : 0U;
#elif SERVER_GE_11
            if (Base is FirearmPickup firearmPickup)
                return firearmPickup.Status.Attachments;
            return 0U;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_GE_8 && SERVER_LE_9
            SetAttachments((int)(value & 0xFF), (int)((value >> 8) & 0xFF), (int)((value >> 16) & 0xFF));
#elif SERVER_IS_10
            SetAttachments((int)(value & 0xFF), (int)((value >> 8) & 0xFF), (int)((value >> 16) & 0xFF));
#elif SERVER_GE_14
            if (Base is FirearmPickup firearmPickup)
                FirearmModules.SetPickupAttachments(firearmPickup, value);
#elif SERVER_GE_11
            if (Base is FirearmPickup firearmPickup)
            {
                uint validated = value;
                if (InventoryItemLoader.AvailableItems.TryGetValue(Base.Info.ItemId, out ItemBase itemTemplate) &&
                    itemTemplate is Firearm firearmTemplate)
                {
                    validated = firearmTemplate.ValidateAttachmentsCode(value);
                }

                FirearmStatusFlags flags = firearmPickup.Status.Flags | FirearmStatusFlags.MagazineInserted;
                firearmPickup.NetworkStatus = new FirearmStatus(firearmPickup.Status.Ammo, flags, validated);
            }
#endif
        }
    }

    public int SightAttachment
    {
        get
        {
#if SERVER_GE_8 && SERVER_LE_9
            return Base?.info.weaponMods != null && Base.info.weaponMods.Length > 0 ? Base.info.weaponMods[0] : 0;
#elif SERVER_IS_10
            return Base != null ? Base.weaponMods.Sight : 0;
#elif SERVER_GE_11
            return Base is FirearmPickup fp ? GetPickupSlotAttachmentIndex(fp, AttachmentSlot.Sight) : 0;
#else
            return 0;
#endif
        }

        set
        {
            SetAttachments(value, BarrelAttachment, OtherAttachment);
        }
    }

    public int BarrelAttachment
    {
        get
        {
#if SERVER_GE_8 && SERVER_LE_9
            return Base?.info.weaponMods != null && Base.info.weaponMods.Length > 1 ? Base.info.weaponMods[1] : 0;
#elif SERVER_IS_10
            return Base != null ? Base.weaponMods.Barrel : 0;
#elif SERVER_GE_11
            return Base is FirearmPickup fp ? GetPickupSlotAttachmentIndex(fp, AttachmentSlot.Barrel) : 0;
#else
            return 0;
#endif
        }

        set
        {
            SetAttachments(SightAttachment, value, OtherAttachment);
        }
    }

    public int OtherAttachment
    {
        get
        {
#if SERVER_GE_8 && SERVER_LE_9
            return Base?.info.weaponMods != null && Base.info.weaponMods.Length > 2 ? Base.info.weaponMods[2] : 0;
#elif SERVER_IS_10
            return Base != null ? Base.weaponMods.Other : 0;
#elif SERVER_GE_11
            if (Base is FirearmPickup fp)
            {
                int side = GetPickupSlotAttachmentIndex(fp, AttachmentSlot.SideRail);
                return side >= 0 ? side : Mathf.Max(0, GetPickupSlotAttachmentIndex(fp, AttachmentSlot.BottomRail));
            }

            return 0;
#else
            return 0;
#endif
        }

        set
        {
            SetAttachments(SightAttachment, BarrelAttachment, value);
        }
    }

    public void SetAttachments(uint attachmentsCode) => AttachmentsCode = attachmentsCode;

    public void SetAttachments(int sight, int barrel, int other)
    {
        if (Base == null)
            return;

#if SERVER_GE_8 && SERVER_LE_9
        global::Pickup.PickupInfo info = Base.info;
        info.weaponMods = new int[] { Mathf.Max(0, sight), Mathf.Max(0, barrel), Mathf.Max(0, other) };
        Base.Networkinfo = info;
#elif SERVER_IS_10
        Base.NetworkweaponMods = new global::Pickup.WeaponModifiers(true, Mathf.Max(0, sight), Mathf.Max(0, barrel), Mathf.Max(0, other));
#elif SERVER_GE_11
        if (Base is FirearmPickup firearmPickup &&
            InventoryItemLoader.AvailableItems.TryGetValue(Base.Info.ItemId, out ItemBase itemTemplate) &&
            itemTemplate is Firearm firearmTemplate)
        {
#if SERVER_GE_14
            uint code = FirearmModules.GetPickupAttachments(firearmPickup);
#else
            uint code = firearmPickup.Status.Attachments;
#endif
            code = SetCodeSlotIndex(firearmTemplate, code, AttachmentSlot.Sight, sight, out _);
            code = SetCodeSlotIndex(firearmTemplate, code, AttachmentSlot.Barrel, barrel, out _);
            code = SetCodeSlotIndex(firearmTemplate, code, AttachmentSlot.SideRail, other, out bool hadSide);
            if (!hadSide)
                code = SetCodeSlotIndex(firearmTemplate, code, AttachmentSlot.BottomRail, other, out _);

            AttachmentsCode = code;
        }
#endif
    }

#if SERVER_GE_11
    private static int GetPickupSlotAttachmentIndex(FirearmPickup fp, AttachmentSlot slot)
    {
        if (fp == null ||
            !InventoryItemLoader.AvailableItems.TryGetValue(fp.Info.ItemId, out ItemBase itemTemplate) ||
            itemTemplate is not Firearm firearmTemplate ||
            firearmTemplate.Attachments == null)
        {
            return -1;
        }

#if SERVER_GE_14
        uint code = FirearmModules.GetPickupAttachments(fp);
#else
        uint code = fp.Status.Attachments;
#endif
        uint bit = 1U;
        int slotIndex = 0;
        for (int i = 0; i < firearmTemplate.Attachments.Length; i++)
        {
            if (firearmTemplate.Attachments[i].Slot == slot)
            {
                if ((code & bit) == bit)
                    return slotIndex;
                slotIndex++;
            }

            bit *= 2U;
        }

        return slotIndex > 0 ? 0 : -1;
    }

    private static uint SetCodeSlotIndex(Firearm firearmTemplate, uint currentCode, AttachmentSlot slot, int targetSlotIndex, out bool foundSlot)
    {
        foundSlot = false;
        if (firearmTemplate?.Attachments == null)
            return currentCode;

        int countInSlot = 0;
        for (int i = 0; i < firearmTemplate.Attachments.Length; i++)
        {
            if (firearmTemplate.Attachments[i].Slot == slot)
                countInSlot++;
        }

        if (countInSlot == 0)
            return currentCode;

        foundSlot = true;
        int clamped = Mathf.Clamp(targetSlotIndex, 0, countInSlot - 1);
        int currentInSlot = 0;
        uint bit = 1U;
        uint code = currentCode;

        for (int i = 0; i < firearmTemplate.Attachments.Length; i++)
        {
            if (firearmTemplate.Attachments[i].Slot == slot)
            {
                if (currentInSlot == clamped)
                    code |= bit;
                else
                    code &= ~bit;
                currentInSlot++;
            }

            bit *= 2U;
        }

        return code;
    }
#endif

    public Vector3 Position
    {
        get
        {
            if (Base == null)
                return Vector3.zero;

#if SERVER_GE_13
            return Base.Position;
#else
            return Base.transform.position;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_LE_9
            Base.transform.position = value;
            global::Pickup.PickupInfo info = Base.info;
            info.position = value;
            Base.Networkinfo = info;
#elif SERVER_IS_10
            Base.transform.position = value;
            Base.Networkposition = value;
#elif SERVER_IS_11
            Base.transform.position = value;
            PickupSyncInfo info = Base.Info;
            info.Position = value;
            Base.NetworkInfo = info;
#elif SERVER_IS_12
            Base.transform.position = value;
            PickupSyncInfo info = Base.Info;
            info.ServerSetPositionAndRotation(value, Base.transform.rotation);
            Base.NetworkInfo = info;
#elif SERVER_GE_13
            Base.Position = value;
#endif
        }
    }

    public Quaternion Rotation
    {
        get
        {
            if (Base == null)
                return Quaternion.identity;

#if SERVER_GE_13
            return Base.Rotation;
#else
            return Base.transform.rotation;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_LE_9
            Base.transform.rotation = value;
            global::Pickup.PickupInfo info = Base.info;
            info.rotation = value;
            Base.Networkinfo = info;
#elif SERVER_IS_10
            Base.transform.rotation = value;
            Base.Networkrotation = value;
#elif SERVER_IS_11
            Base.transform.rotation = value;
            PickupSyncInfo info = Base.Info;
            info.Rotation = new LowPrecisionQuaternion(value);
            Base.NetworkInfo = info;
#elif SERVER_IS_12
            Base.transform.rotation = value;
            PickupSyncInfo info = Base.Info;
            info.ServerSetPositionAndRotation(Base.transform.position, value);
            Base.NetworkInfo = info;
#elif SERVER_GE_13
            Base.Rotation = value;
#endif
        }
    }

    public Room Room => Room.GetByPosition(Position);

    public Vector3 Scale
    {
        get
        {
            if (Base == null)
                return Vector3.one;

            return Base.transform.localScale;
        }

        set
        {
            if (Base == null || Base.transform.localScale == value)
                return;

            Base.transform.localScale = value;

#if SERVER_GE_9
            if (NetworkServer.active)
            {
                NetworkServer.UnSpawn(Base.gameObject);
                NetworkServer.Spawn(Base.gameObject);
            }
#endif
        }
    }

    public void SetScale(float uniformScale) => Scale = new Vector3(uniformScale, uniformScale, uniformScale);

    public void SetScale(float x, float y, float z) => Scale = new Vector3(x, y, z);

    public bool IsLocked
    {
        get
        {
            if (Base == null)
                return false;

#if SERVER_LE_8
            return false;
#elif SERVER_IS_9
            return Base.info.locked;
#elif SERVER_IS_10
            return Base.Locked;
#elif SERVER_GE_11
            return Base.Info.Locked;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_9
            global::Pickup.PickupInfo info = Base.info;
            info.locked = value;
            Base.Networkinfo = info;
#elif SERVER_IS_10
            Base.Locked = value;
#elif SERVER_GE_11
            PickupSyncInfo info = Base.Info;
            info.Locked = value;
            Base.NetworkInfo = info;
#endif
        }
    }

    public bool InUse
    {
        get
        {
            if (Base == null)
                return false;

#if SERVER_LE_9
            return false;
#elif SERVER_IS_10
            return Base.InUse;
#elif SERVER_GE_11
            return Base.Info.InUse;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_10
            Base.InUse = value;
#elif SERVER_GE_11
            PickupSyncInfo info = Base.Info;
            info.InUse = value;
            Base.NetworkInfo = info;
#endif
        }
    }

    public static List<Pickup> List
    {
        get
        {
            List<Pickup> result = new();
#if SERVER_LE_8
            List<global::Pickup> pickups = global::Pickup.instances;
            if (pickups != null)
            {
                for (int i = 0; i < pickups.Count; i++)
                {
                    if (pickups[i] != null)
                        result.Add(new Pickup(pickups[i]));
                }
            }
#elif SERVER_GE_9 && SERVER_LE_10
            List<global::Pickup> pickups = global::Pickup.Instances;
            if (pickups != null)
            {
                for (int i = 0; i < pickups.Count; i++)
                {
                    if (pickups[i] != null)
                        result.Add(new Pickup(pickups[i]));
                }
            }
#elif SERVER_GE_11
            ItemPickupBase[] pickups = UnityEngine.Object.FindObjectsOfType<ItemPickupBase>();
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null)
                    result.Add(new Pickup(pickups[i]));
            }
#endif
            return result;
        }
    }

#if SERVER_LE_10
    public static Pickup Get(global::Pickup pickup) => pickup != null ? new Pickup(pickup) : null;
#elif SERVER_GE_11
    public static Pickup Get(ItemPickupBase pickup) => pickup != null ? new Pickup(pickup) : null;
#endif

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Player player, float? durability = null) =>
        CreateAndSpawn(itemType, player, durability, null);

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Player player, float? durability, Vector3? scale)
    {
        if (player?.GameObject == null)
            return null;

        Vector3 spawnPos = player.GameObject.transform.position + (Vector3.up * 0.5f);
        Quaternion spawnRot = player.GameObject.transform.rotation;
        return CreateAndSpawn(itemType, spawnPos, spawnRot, durability, scale);
    }

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Player player, int ammo, uint attachmentsCode)
    {
        Pickup pickup = CreateAndSpawn(itemType, player, ammo >= 0 ? (float?)ammo : null, null);
        if (pickup != null)
        {
            pickup.SetAttachments(attachmentsCode);
            if (ammo < 0 && pickup.MaxAmmo > 0)
                pickup.Ammo = pickup.MaxAmmo;
        }

        return pickup;
    }

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Player player, int ammo, int sight, int barrel, int other)
    {
        Pickup pickup = CreateAndSpawn(itemType, player, ammo >= 0 ? (float?)ammo : null, null);
        if (pickup != null)
        {
            pickup.SetAttachments(sight, barrel, other);
            if (ammo < 0 && pickup.MaxAmmo > 0)
                pickup.Ammo = pickup.MaxAmmo;
        }

        return pickup;
    }

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Vector3 position, Quaternion? rotation = null, float? durability = null) =>
        CreateAndSpawn(itemType, position, rotation, durability, null);

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, RelativePosition position, Quaternion? rotation = null, float? durability = null, Vector3? scale = null) =>
        CreateAndSpawn(itemType, position.Position, rotation ?? position.Rotation, durability, scale);

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Vector3 position, Quaternion? rotation, int ammo, uint attachmentsCode, Vector3? scale = null)
    {
        Pickup pickup = CreateAndSpawn(itemType, position, rotation, ammo >= 0 ? (float?)ammo : null, scale);
        if (pickup != null)
        {
            pickup.SetAttachments(attachmentsCode);
            if (ammo < 0 && pickup.MaxAmmo > 0)
                pickup.Ammo = pickup.MaxAmmo;
        }

        return pickup;
    }

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Vector3 position, Quaternion? rotation, int ammo, int sight, int barrel, int other, Vector3? scale = null)
    {
        Pickup pickup = CreateAndSpawn(itemType, position, rotation, ammo >= 0 ? (float?)ammo : null, scale);
        if (pickup != null)
        {
            pickup.SetAttachments(sight, barrel, other);
            if (ammo < 0 && pickup.MaxAmmo > 0)
                pickup.Ammo = pickup.MaxAmmo;
        }

        return pickup;
    }

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Vector3 position, Quaternion? rotation, float? durability, Vector3? scale)
    {
        if (itemType == null || itemType == Enums.ItemType.None)
            return null;

        Quaternion rot = rotation ?? Quaternion.identity;

#if SERVER_LE_8
        Inventory hostInv = global::Pickup.inv != null
            ? global::Pickup.inv
            : (PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<Inventory>() : null);

        int id = itemType.Value;
        if (hostInv == null || hostInv.pickupPrefab == null || hostInv.availableItems == null || id < 0 || id >= hostInv.availableItems.Length)
            return null;

        float dur = durability ?? (itemType.IsAmmo ? 15f : hostInv.availableItems[id].durability);
        GameObject go = UnityEngine.Object.Instantiate(hostInv.pickupPrefab);
        if (scale.HasValue)
            go.transform.localScale = scale.Value;
        NetworkServer.Spawn(go);
        global::Pickup spawnedPickup = go.GetComponent<global::Pickup>();
        spawnedPickup.SetupPickup(new global::Pickup.PickupInfo
        {
            position = position,
            rotation = rot,
            itemId = id,
            durability = dur,
#if SERVER_IS_8
            weaponMods = new int[3],
#endif
        });

        return new Pickup(spawnedPickup);
#elif SERVER_IS_9
        Inventory hostInv = global::Pickup.Inv != null
            ? global::Pickup.Inv
            : (PlayerManager.localPlayer != null ? PlayerManager.localPlayer.GetComponent<Inventory>() : null);

        global::Item itemDef = hostInv != null ? hostInv.GetItemByID(itemType.Value) : null;
        if (hostInv == null || itemDef == null)
            return null;

        float dur = durability ?? (itemType.IsAmmo ? 15f : itemDef.durability);
        global::Pickup spawnedPickup = hostInv.SetPickup(itemType.Value, dur, position, rot, 0, 0, 0);
        if (spawnedPickup == null)
            return null;

        Pickup wrapper = new(spawnedPickup);
        if (scale.HasValue)
            wrapper.Scale = scale.Value;
        return wrapper;
#elif SERVER_IS_10
        Inventory hostInv = global::Pickup.Inv != null
            ? global::Pickup.Inv
            : (ReferenceHub.HostHub != null ? ReferenceHub.HostHub.inventory : null);

        global::Item itemDef = hostInv != null ? hostInv.GetItemByID(itemType.Value) : null;
        if (hostInv == null || itemDef == null)
            return null;

        float dur = durability ?? (itemType.IsAmmo ? 15f : itemDef.durability);
        global::Pickup spawnedPickup = hostInv.SetPickup(itemType.Value, dur, position, rot, 0, 0, 0, true);
        if (spawnedPickup == null)
            return null;

        Pickup wrapper = new(spawnedPickup);
        if (scale.HasValue)
            wrapper.Scale = scale.Value;
        return wrapper;
#elif SERVER_IS_11
        if (!InventoryItemLoader.AvailableItems.TryGetValue(itemType.Value, out ItemBase itemTemplate) || itemTemplate?.PickupDropModel == null)
            return null;

        PickupSyncInfo psi = new()
        {
            ItemId = itemType.Value,
            Serial = ItemSerialGenerator.GenerateNext(),
            Weight = itemTemplate.Weight,
            Position = position,
            Rotation = new LowPrecisionQuaternion(rot),
        };

        ItemPickupBase ipb = UnityEngine.Object.Instantiate(itemTemplate.PickupDropModel, position, rot);
        if (scale.HasValue)
            ipb.transform.localScale = scale.Value;
        ipb.NetworkInfo = psi;
        NetworkServer.Spawn(ipb.gameObject);
        ipb.InfoReceived(default, psi);

        Pickup wrapper = new(ipb);
        InitializeSpawnedPickupState(wrapper, itemTemplate, durability);
        return wrapper;
#elif SERVER_IS_12
        if (!InventoryItemLoader.AvailableItems.TryGetValue(itemType.Value, out ItemBase itemTemplate) || itemTemplate?.PickupDropModel == null)
            return null;

        PickupSyncInfo psi = new(itemType.Value, position, rot, itemTemplate.Weight);
        ItemPickupBase ipb = UnityEngine.Object.Instantiate(itemTemplate.PickupDropModel, position, rot);
        if (scale.HasValue)
            ipb.transform.localScale = scale.Value;
        ipb.NetworkInfo = psi;
        NetworkServer.Spawn(ipb.gameObject);
        ipb.InfoReceived(default, psi);

        Pickup wrapper = new(ipb);
        InitializeSpawnedPickupState(wrapper, itemTemplate, durability);
        return wrapper;
#elif SERVER_GE_13
        if (!InventoryItemLoader.AvailableItems.TryGetValue(itemType.Value, out ItemBase itemTemplate) || itemTemplate?.PickupDropModel == null)
            return null;

        PickupSyncInfo psi = new(itemType.Value, itemTemplate.Weight);
        ItemPickupBase ipb = InventoryExtensions.ServerCreatePickup(itemTemplate, psi, position, rot, true);

        Pickup wrapper = new(ipb);
        if (scale.HasValue)
            wrapper.Scale = scale.Value;
        InitializeSpawnedPickupState(wrapper, itemTemplate, durability);
        return wrapper;
#endif
    }

#if SERVER_GE_11
    private static void InitializeSpawnedPickupState(Pickup wrapper, ItemBase itemTemplate, float? durability)
    {
#if SERVER_GE_14
        if (wrapper?.Base is FirearmPickup firearmPickup && itemTemplate is Firearm firearmTemplate)
        {
            FirearmModules.SetPickupAttachments(firearmPickup, firearmTemplate.ValidateAttachmentsCode(0U));
            int ammo = durability.HasValue ? Mathf.RoundToInt(durability.Value) : FirearmModules.GetMaxAmmo(firearmTemplate.ItemTypeId);
            FirearmModules.SetPickupAmmo(firearmPickup, ammo);
        }
#else
        if (wrapper?.Base is FirearmPickup firearmPickup && itemTemplate is Firearm firearmTemplate)
        {
            uint defaultCode = firearmTemplate.ValidateAttachmentsCode(0U);
            byte defaultAmmo = firearmTemplate.AmmoManagerModule != null ? firearmTemplate.AmmoManagerModule.MaxAmmo : (byte)0;
            byte ammo = durability.HasValue
                ? (byte)Mathf.Clamp(Mathf.RoundToInt(durability.Value), 0, byte.MaxValue)
                : defaultAmmo;
            FirearmStatusFlags flags = ammo > 0 ? FirearmStatusFlags.MagazineInserted : FirearmStatusFlags.None;
            firearmPickup.NetworkStatus = new FirearmStatus(ammo, flags, defaultCode);
        }
#endif
        else if (durability.HasValue)
        {
            wrapper.Durability = durability.Value;
        }
        else if (wrapper?.Base is AmmoPickup ammoPickup && ammoPickup.SavedAmmo == 0)
        {
            ammoPickup.NetworkSavedAmmo = 30;
        }
    }
#endif

    public static int ClearAll()
    {
        List<Pickup> all = List;
        int destroyed = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Destroy())
                destroyed++;
        }

        return destroyed;
    }

    public static int ClearAll(Enums.ItemType itemType)
    {
        if (itemType == null || itemType == Enums.ItemType.None)
            return 0;

        List<Pickup> all = List;
        int destroyed = 0;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Type == itemType && all[i].Destroy())
                destroyed++;
        }

        return destroyed;
    }

    public bool Destroy()
    {
        if (Base == null)
            return false;

#if SERVER_LE_10
        Base.Delete();
#elif SERVER_GE_11
        Base.DestroySelf();
#endif
        return true;
    }

    public void HideFrom(Player receiver) => NetworkHelper.SendDestroyMessage(NetworkIdentity, receiver);

    public void HideFrom(IEnumerable<Player> receivers) => NetworkHelper.SendDestroyMessage(NetworkIdentity, receivers);

    public void HideFromAll() => NetworkHelper.SendDestroyMessage(NetworkIdentity, Player.List);

    public void ShowTo(Player receiver) => NetworkHelper.SendSpawnMessage(NetworkIdentity, receiver);

    public void ShowTo(IEnumerable<Player> receivers) => NetworkHelper.SendSpawnMessage(NetworkIdentity, receivers);

    public void ShowToAll() => NetworkHelper.SendSpawnMessage(NetworkIdentity, Player.List);

    public void Resync(Player receiver) => NetworkHelper.ResyncNetworkIdentity(NetworkIdentity, receiver);

    public void Resync(IEnumerable<Player> receivers = null)
    {
        IEnumerable<Player> targets = receivers ?? Player.List;
        foreach (Player receiver in targets)
        {
            if (receiver != null)
                Resync(receiver);
        }
    }

    public void ResyncToAll() => Resync((IEnumerable<Player>)null);

    public static Pickup SpawnFor(Enums.ItemType itemType, Player receiver, float? durability = null)
    {
        if (receiver?.GameObject == null)
            return null;

        Pickup pickup = CreateAndSpawn(itemType, receiver, durability);
        if (pickup != null)
        {
            foreach (Player p in Player.List)
            {
                if (p != null && p != receiver)
                    pickup.HideFrom(p);
            }
        }

        return pickup;
    }

    public static Pickup SpawnFor(Enums.ItemType itemType, Player receiver, Vector3 position, Quaternion? rotation = null, float? durability = null, Vector3? scale = null)
    {
        if (receiver == null)
            return null;

        Pickup pickup = CreateAndSpawn(itemType, position, rotation, durability, scale);
        if (pickup != null)
        {
            foreach (Player p in Player.List)
            {
                if (p != null && p != receiver)
                    pickup.HideFrom(p);
            }
        }

        return pickup;
    }

    public static Pickup SpawnFor(Enums.ItemType itemType, IEnumerable<Player> receivers, Vector3 position, Quaternion? rotation = null, float? durability = null, Vector3? scale = null)
    {
        if (receivers == null)
            return null;

        HashSet<int> allowedIds = new();
        foreach (Player r in receivers)
        {
            if (r != null && r.Id > 0)
                allowedIds.Add(r.Id);
        }

        Pickup pickup = CreateAndSpawn(itemType, position, rotation, durability, scale);
        if (pickup != null)
        {
            foreach (Player p in Player.List)
            {
                if (p != null && !allowedIds.Contains(p.Id))
                    pickup.HideFrom(p);
            }
        }

        return pickup;
    }

    public bool Equals(Pickup other)
    {
        if (ReferenceEquals(other, null))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return Base == other.Base;
    }

    public override bool Equals(object obj) => obj is Pickup other && Equals(other);

    public override int GetHashCode() => Base != null ? Base.GetHashCode() : 0;

    public override string ToString() => $"{Type} Pickup (#{Serial})";
}
