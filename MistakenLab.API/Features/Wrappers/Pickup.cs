using System;
using System.Collections.Generic;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Ammo;
using InventorySystem.Items.MicroHID;
using InventorySystem.Items.Pickups;
using InventorySystem.Items.Radio;
#endif
using MistakenLab.API.Enums;
using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Mirror;
#endif

namespace MistakenLab.API.Features.Wrappers;

public class Pickup : IEquatable<Pickup>
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public global::Pickup Base { get; }

    internal Pickup(global::Pickup pickup)
    {
        Base = pickup;
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public ItemPickupBase Base { get; }

    internal Pickup(ItemPickupBase pickup)
    {
        Base = pickup;
    }
#endif

    public GameObject GameObject => Base != null ? Base.gameObject : null;

    public int Serial =>
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        Base != null ? Base.GetInstanceID() : 0;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        Base != null ? Base.Info.Serial : 0;
#endif

    public Enums.ItemType Type
    {
        get
        {
            if (Base == null)
                return Enums.ItemType.None;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            return new Enums.ItemType(Base.info.itemId);
#elif SERVER_IS_9 || SERVER_IS_10
            return new Enums.ItemType(Base.ItemId);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return new Enums.ItemType(Base.Info.ItemId);
#endif
        }

        set
        {
            if (Base == null || value == null)
                return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            global::Pickup.PickupInfo info = Base.info;
            info.itemId = value.Value;
            Base.Networkinfo = info;
#elif SERVER_IS_9 || SERVER_IS_10
            Base.ItemId = value.Value;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return Base.info.durability;
#elif SERVER_IS_10
            return Base.durability;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Base is FirearmPickup firearmPickup)
                return firearmPickup.Status.Ammo;
            if (Base is AmmoPickup ammoPickup)
                return ammoPickup.SavedAmmo;
            if (Base is MicroHIDPickup hidPickup)
                return hidPickup.Energy * 100f;
            if (Base is RadioPickup radioPickup)
                return radioPickup.SavedBattery * 100f;

            return 0f;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            global::Pickup.PickupInfo info = Base.info;
            info.durability = value;
            Base.Networkinfo = info;
#elif SERVER_IS_10
            Base.Networkdurability = value;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

    public Vector3 Position
    {
        get
        {
            if (Base == null)
                return Vector3.zero;

#if SERVER_IS_13
            return Base.Position;
#else
            return Base.transform.position;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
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
#elif SERVER_IS_13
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

#if SERVER_IS_13
            return Base.Rotation;
#else
            return Base.transform.rotation;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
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
#elif SERVER_IS_13
            Base.Rotation = value;
#endif
        }
    }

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

#if SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            return false;
#elif SERVER_IS_9
            return Base.info.locked;
#elif SERVER_IS_10
            return Base.Locked;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return false;
#elif SERVER_IS_10
            return Base.InUse;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Base.Info.InUse;
#endif
        }

        set
        {
            if (Base == null)
                return;

#if SERVER_IS_10
            Base.InUse = value;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
            global::Pickup[] pickups = UnityEngine.Object.FindObjectsOfType<global::Pickup>();
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null)
                    result.Add(new Pickup(pickups[i]));
            }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
    public static Pickup Get(global::Pickup pickup) => pickup != null ? new Pickup(pickup) : null;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Vector3 position, Quaternion? rotation = null, float? durability = null) =>
        CreateAndSpawn(itemType, position, rotation, durability, null);

    public static Pickup CreateAndSpawn(Enums.ItemType itemType, Vector3 position, Quaternion? rotation, float? durability, Vector3? scale)
    {
        if (itemType == null || itemType == Enums.ItemType.None)
            return null;

        Quaternion rot = rotation ?? Quaternion.identity;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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
        if (durability.HasValue)
            wrapper.Durability = durability.Value;
        else if (ipb is AmmoPickup ammoPickup && ammoPickup.SavedAmmo == 0)
            ammoPickup.NetworkSavedAmmo = 30;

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
        if (durability.HasValue)
            wrapper.Durability = durability.Value;
        else if (ipb is AmmoPickup ammoPickup && ammoPickup.SavedAmmo == 0)
            ammoPickup.NetworkSavedAmmo = 30;

        return wrapper;
#elif SERVER_IS_13
        if (!InventoryItemLoader.AvailableItems.TryGetValue(itemType.Value, out ItemBase itemTemplate) || itemTemplate?.PickupDropModel == null)
            return null;

        PickupSyncInfo psi = new(itemType.Value, itemTemplate.Weight);
        ItemPickupBase ipb = InventoryExtensions.ServerCreatePickup(itemTemplate, psi, position, rot, true);

        Pickup wrapper = new(ipb);
        if (scale.HasValue)
            wrapper.Scale = scale.Value;
        if (durability.HasValue)
            wrapper.Durability = durability.Value;
        else if (ipb is AmmoPickup ammoPickup && ammoPickup.SavedAmmo == 0)
            ammoPickup.NetworkSavedAmmo = 30;

        return wrapper;
#endif
    }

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

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        Base.Delete();
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        Base.DestroySelf();
#endif
        return true;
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
