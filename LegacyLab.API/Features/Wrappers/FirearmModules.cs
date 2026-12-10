#if SERVER_GE_14
using InventorySystem;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Attachments;
using InventorySystem.Items.Firearms.Modules;
using InventorySystem.Items.MicroHID.Modules;

using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// v14+ firearms keep their state in modules (and, for items on the ground, in per-serial module data) instead of a
/// single <c>FirearmStatus</c>. This keeps that lookup in one place for <see cref="Item"/>, <see cref="Pickup"/> and
/// <see cref="Player"/>.
/// </summary>
/// <remarks>
/// "Ammo" is the ammo in the primary container (magazine or cylinder); a round already in the chamber is not counted.
/// </remarks>
internal static class FirearmModules
{
    internal static int GetAmmo(Firearm firearm)
    {
        return firearm != null && firearm.TryGetModule(out IPrimaryAmmoContainerModule ammo, true) ? ammo.AmmoStored : 0;
    }

    internal static void SetAmmo(Firearm firearm, int value)
    {
        if (firearm == null || !firearm.TryGetModule(out IPrimaryAmmoContainerModule ammo, true))
            return;

        value = Mathf.Max(0, value);
        if (value > 0 && ammo is MagazineModule magazine && !magazine.MagazineInserted)
            magazine.ServerInsertEmptyMagazine();

        ammo.ServerModifyAmmo(value - ammo.AmmoStored);
    }

    internal static int GetMaxAmmo(Firearm firearm)
    {
        return firearm != null && firearm.TryGetModule(out IPrimaryAmmoContainerModule ammo, true) ? ammo.AmmoMax : 0;
    }

    internal static int GetMaxAmmo(ItemType type)
    {
        return ModulesUtils.TryGetModuleTemplate(type, out IPrimaryAmmoContainerModule ammo) ? ammo.AmmoMax : 0;
    }

    internal static void SetAttachments(Firearm firearm, uint code)
    {
        if (firearm == null)
            return;

        firearm.ApplyAttachmentsCode(code, true);
        AttachmentCodeSync.ServerResendAttachmentCode(firearm);
    }

    internal static int GetPickupAmmo(FirearmPickup pickup)
    {
        return pickup != null && ModulesUtils.TryGetModuleTemplate(pickup.Info.ItemId, out IPrimaryAmmoContainerModule ammo)
            ? ammo.GetAmmoStoredForSerial(pickup.Info.Serial)
            : 0;
    }

    /// <summary>
    /// Sets the ammo of a firearm on the ground. Only magazine-fed firearms keep it per serial; for the others
    /// (revolver cylinders) this does nothing and returns <see langword="false"/>.
    /// </summary>
    internal static bool SetPickupAmmo(FirearmPickup pickup, int value)
    {
        if (pickup == null || !ModulesUtils.TryGetModuleTemplate(pickup.Info.ItemId, out MagazineModule magazine))
            return false;

        magazine.ServerSetInstanceAmmo(pickup.Info.Serial, Mathf.Max(0, value));
        return true;
    }

    internal static uint GetPickupAttachments(FirearmPickup pickup)
    {
        return pickup != null && AttachmentCodeSync.TryGet(pickup.Info.Serial, out uint code) ? code : 0U;
    }

    internal static void SetPickupAttachments(FirearmPickup pickup, uint code)
    {
        if (pickup == null)
            return;

        if (InventoryItemLoader.TryGetItem(pickup.Info.ItemId, out Firearm template))
            code = template.ValidateAttachmentsCode(code);

        AttachmentCodeSync.ServerSetCode(pickup.Info.Serial, code);
    }

    internal static float GetMicroHidEnergy(ushort serial) => EnergyManagerModule.GetEnergy(serial);

    internal static void SetMicroHidEnergy(ushort serial, float energy)
    {
        if (InventoryItemLoader.TryGetItem(ItemType.MicroHID, out InventorySystem.Items.MicroHID.MicroHIDItem template) && template.EnergyManager != null)
            template.EnergyManager.ServerSetEnergy(serial, energy);
    }
}
#endif
