using System;
using System.Collections.Generic;

#if SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using ItemTypes = global::ItemType;
#endif

namespace MistakenLab.API.Enums;

public class ItemType : IEquatable<ItemType>
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
    internal ItemType(int value)
    {
        Value = value;
    }

    public int Value { get; private set; }
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    internal ItemType(ItemTypes value)
    {
        Value = value;
    }

    public ItemTypes Value { get; private set; }
#endif

    public static ItemType None { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(-1);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.None);
#endif

    public static ItemType KeycardJanitor { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(0);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardJanitor);
#endif

    public static ItemType KeycardScientist { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(1);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardScientist);
#endif

    public static ItemType KeycardScientistMajor { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(2);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.KeycardScientistMajor);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardResearchCoordinator);
#endif

    public static ItemType KeycardResearchCoordinator => KeycardScientistMajor;

    public static ItemType KeycardZoneManager { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(3);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardZoneManager);
#endif

    public static ItemType KeycardGuard { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(4);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardGuard);
#endif

    public static ItemType KeycardSeniorGuard { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(5);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.KeycardSeniorGuard);
#elif SERVER_IS_11 || SERVER_IS_12
        new ItemType(ItemTypes.KeycardNTFOfficer);
#elif SERVER_IS_13
        new ItemType(ItemTypes.KeycardMTFPrivate);
#endif

    public static ItemType KeycardNTFOfficer => KeycardSeniorGuard;

    public static ItemType KeycardMTFPrivate => KeycardSeniorGuard;

    public static ItemType KeycardContainmentEngineer { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(6);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardContainmentEngineer);
#endif

    public static ItemType KeycardNTFLieutenant { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(7);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        new ItemType(ItemTypes.KeycardNTFLieutenant);
#elif SERVER_IS_13
        new ItemType(ItemTypes.KeycardMTFOperative);
#endif

    public static ItemType KeycardMTFOperative => KeycardNTFLieutenant;

    public static ItemType KeycardNTFCommander { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(8);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        new ItemType(ItemTypes.KeycardNTFCommander);
#elif SERVER_IS_13
        new ItemType(ItemTypes.KeycardMTFCaptain);
#endif

    public static ItemType KeycardMTFCaptain => KeycardNTFCommander;

    public static ItemType KeycardFacilityManager { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(9);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardFacilityManager);
#endif

    public static ItemType KeycardChaosInsurgency { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(10);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardChaosInsurgency);
#endif

    public static ItemType KeycardO5 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(11);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.KeycardO5);
#endif

    public static ItemType Radio { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(12);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Radio);
#endif

    public static ItemType GunCOM15 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(13);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunCOM15);
#endif

    public static ItemType Medkit { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(14);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Medkit);
#endif

    public static ItemType Flashlight { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(15);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Flashlight);
#endif

    public static ItemType MicroHID { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(16);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.MicroHID);
#endif

    public static ItemType SCP500 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(17);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP500);
#endif

    public static ItemType SCP207 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(18);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP207);
#endif

    public static ItemType WeaponManagerTablet { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(19);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.WeaponManagerTablet);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        ItemType.None;
#endif

    public static ItemType Ammo12gauge { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Ammo12gauge);
#endif

    public static ItemType GunE11SR { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(20);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunE11SR);
#endif

    public static ItemType GunProject90 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(21);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.GunProject90);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunCrossvec);
#endif

    public static ItemType GunCrossvec => GunProject90;

    public static ItemType Ammo556 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(22);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.Ammo556);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Ammo556x45);
#endif

    public static ItemType Ammo556x45 => Ammo556;

    public static ItemType GunMP7 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(23);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.GunMP7);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunFSP9);
#endif

    public static ItemType GunFSP9 => GunMP7;

    public static ItemType GunLogicer { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(24);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunLogicer);
#endif

    public static ItemType GrenadeFrag { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(25);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.GrenadeFrag);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GrenadeHE);
#endif

    public static ItemType GrenadeHE => GrenadeFrag;

    public static ItemType GrenadeFlash { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(26);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GrenadeFlash);
#endif

    public static ItemType Disarmer { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(27);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.Disarmer);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        ItemType.None;
#endif

    public static ItemType Ammo44cal { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Ammo44cal);
#endif

    public static ItemType Ammo762 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(28);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.Ammo762);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Ammo762x39);
#endif

    public static ItemType Ammo762x39 => Ammo762;

    public static ItemType Ammo9mm { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(29);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.Ammo9mm);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Ammo9x19);
#endif

    public static ItemType Ammo9x19 => Ammo9mm;

    public static ItemType GunUSP { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(30);
#elif SERVER_IS_9 || SERVER_IS_10
        new ItemType(ItemTypes.GunUSP);
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunCOM18);
#endif

    public static ItemType GunCOM18 => GunUSP;

    public static ItemType SCP018 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(31);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP018);
#endif

    public static ItemType SCP268 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(32);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP268);
#endif

    public static ItemType Adrenaline { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(33);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Adrenaline);
#endif

    public static ItemType Painkillers { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(34);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Painkillers);
#endif

    public static ItemType Coin { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        new ItemType(35);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Coin);
#endif

    public static ItemType ArmorLight { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.ArmorLight);
#endif

    public static ItemType ArmorCombat { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.ArmorCombat);
#endif

    public static ItemType ArmorHeavy { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.ArmorHeavy);
#endif

    public static ItemType GunRevolver { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunRevolver);
#endif

    public static ItemType GunAK { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunAK);
#endif

    public static ItemType GunShotgun { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunShotgun);
#endif

    public static ItemType SCP330 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP330);
#endif

    public static ItemType SCP2176 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP2176);
#endif

    public static ItemType SCP244a { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP244a);
#endif

    public static ItemType SCP244b { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP244b);
#endif

    public static ItemType SCP1853 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP1853);
#endif

    public static ItemType ParticleDisruptor { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        ItemType.None;
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.ParticleDisruptor);
#endif

    public static ItemType GunCom45 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        ItemType.None;
#elif SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.GunCom45);
#endif

    public static ItemType SCP1576 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        ItemType.None;
#elif SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.SCP1576);
#endif

    public static ItemType Jailbird { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
        ItemType.None;
#elif SERVER_IS_12 || SERVER_IS_13
        new ItemType(ItemTypes.Jailbird);
#endif

    public static ItemType AntiSCP207 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        ItemType.None;
#elif SERVER_IS_13
        new ItemType(ItemTypes.AntiSCP207);
#endif

    public static ItemType GunFRMG0 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        ItemType.None;
#elif SERVER_IS_13
        new ItemType(ItemTypes.GunFRMG0);
#endif

    public static ItemType GunA7 { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        ItemType.None;
#elif SERVER_IS_13
        new ItemType(ItemTypes.GunA7);
#endif

    public static ItemType Lantern { get; } =
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12
        ItemType.None;
#elif SERVER_IS_13
        new ItemType(ItemTypes.Lantern);
#endif

    #region Category Helpers

    public bool IsKeycard
    {
        get
        {
            int id = ToInt();
            return id >= 0 && id <= 11;
        }
    }

    public bool IsWeapon
    {
        get
        {
            int id = ToInt();
            return id == 13 || id == 16 || id == 20 || id == 21 || id == 23 || id == 24 || id == 30 ||
                   id == 39 || id == 40 || id == 41 || id == 47 || id == 48 || id == 50 || id == 52 || id == 53;
        }
    }

    public bool IsMedical
    {
        get
        {
            int id = ToInt();
            return id == 14 || id == 17 || id == 33 || id == 34;
        }
    }

    public bool IsScp
    {
        get
        {
            int id = ToInt();
            return id == 17 || id == 18 || id == 31 || id == 32 || id == 42 || id == 43 || id == 44 || id == 45 || id == 46 || id == 49 || id == 51;
        }
    }

    public bool IsArmor
    {
        get
        {
            int id = ToInt();
            return id == 36 || id == 37 || id == 38;
        }
    }

    public bool IsThrowable
    {
        get
        {
            int id = ToInt();
            return id == 25 || id == 26 || id == 31 || id == 43;
        }
    }

    public bool IsAmmo
    {
        get
        {
            int id = ToInt();
#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return id == 19 || id == 22 || id == 27 || id == 28 || id == 29;
#else
            return id == 22 || id == 28 || id == 29;
#endif
        }
    }

    #endregion

    public int ToInt()
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return Value;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return (int)Value;
#endif
    }

    public static ItemType FromInt(int value)
    {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
        return new ItemType(value);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return new ItemType((ItemTypes)value);
#endif
    }

    private static readonly Dictionary<string, Func<ItemType>> NamedItems = new(StringComparer.OrdinalIgnoreCase)
    {
        { "none", () => None },
        { "keycardjanitor", () => KeycardJanitor },
        { "janitor", () => KeycardJanitor },
        { "keycardscientist", () => KeycardScientist },
        { "scientist", () => KeycardScientist },
        { "keycardscientistmajor", () => KeycardScientistMajor },
        { "keycardresearchcoordinator", () => KeycardResearchCoordinator },
        { "keycardzonemanager", () => KeycardZoneManager },
        { "keycardguard", () => KeycardGuard },
        { "guard", () => KeycardGuard },
        { "keycardseniorguard", () => KeycardSeniorGuard },
        { "keycardntfofficer", () => KeycardNTFOfficer },
        { "keycardmtfprivate", () => KeycardMTFPrivate },
        { "keycardcontainmentengineer", () => KeycardContainmentEngineer },
        { "keycardntflieutenant", () => KeycardNTFLieutenant },
        { "keycardmtfoperative", () => KeycardMTFOperative },
        { "keycardntfcommander", () => KeycardNTFCommander },
        { "keycardmtfcaptain", () => KeycardMTFCaptain },
        { "keycardfacilitymanager", () => KeycardFacilityManager },
        { "keycardchaosinsurgency", () => KeycardChaosInsurgency },
        { "chaos", () => KeycardChaosInsurgency },
        { "keycardo5", () => KeycardO5 },
        { "o5", () => KeycardO5 },
        { "radio", () => Radio },
        { "guncom15", () => GunCOM15 },
        { "com15", () => GunCOM15 },
        { "medkit", () => Medkit },
        { "flashlight", () => Flashlight },
        { "microhid", () => MicroHID },
        { "hid", () => MicroHID },
        { "scp500", () => SCP500 },
        { "scp207", () => SCP207 },
        { "weaponmanagertablet", () => WeaponManagerTablet },
        { "tablet", () => WeaponManagerTablet },
        { "ammo12gauge", () => Ammo12gauge },
        { "gune11sr", () => GunE11SR },
        { "e11sr", () => GunE11SR },
        { "e11", () => GunE11SR },
        { "gunproject90", () => GunProject90 },
        { "p90", () => GunProject90 },
        { "guncrossvec", () => GunCrossvec },
        { "crossvec", () => GunCrossvec },
        { "ammo556", () => Ammo556 },
        { "ammo556x45", () => Ammo556x45 },
        { "gunmp7", () => GunMP7 },
        { "mp7", () => GunMP7 },
        { "gunfsp9", () => GunFSP9 },
        { "fsp9", () => GunFSP9 },
        { "gunlogicer", () => GunLogicer },
        { "logicer", () => GunLogicer },
        { "grenadefrag", () => GrenadeFrag },
        { "frag", () => GrenadeFrag },
        { "grenadehe", () => GrenadeHE },
        { "he", () => GrenadeHE },
        { "grenadeflash", () => GrenadeFlash },
        { "flash", () => GrenadeFlash },
        { "disarmer", () => Disarmer },
        { "ammo44cal", () => Ammo44cal },
        { "ammo762", () => Ammo762 },
        { "ammo762x39", () => Ammo762x39 },
        { "ammo9mm", () => Ammo9mm },
        { "ammo9x19", () => Ammo9x19 },
        { "gunusp", () => GunUSP },
        { "usp", () => GunUSP },
        { "guncom18", () => GunCOM18 },
        { "com18", () => GunCOM18 },
        { "scp018", () => SCP018 },
        { "scp268", () => SCP268 },
        { "adrenaline", () => Adrenaline },
        { "painkillers", () => Painkillers },
        { "coin", () => Coin },
        { "armorlight", () => ArmorLight },
        { "armorcombat", () => ArmorCombat },
        { "armorheavy", () => ArmorHeavy },
        { "gunrevolver", () => GunRevolver },
        { "revolver", () => GunRevolver },
        { "gunak", () => GunAK },
        { "ak", () => GunAK },
        { "gunshotgun", () => GunShotgun },
        { "shotgun", () => GunShotgun },
        { "scp330", () => SCP330 },
        { "scp2176", () => SCP2176 },
        { "scp244a", () => SCP244a },
        { "scp244b", () => SCP244b },
        { "scp1853", () => SCP1853 },
        { "particledisruptor", () => ParticleDisruptor },
        { "guncom45", () => GunCom45 },
        { "com45", () => GunCom45 },
        { "scp1576", () => SCP1576 },
        { "jailbird", () => Jailbird },
        { "antiscp207", () => AntiSCP207 },
        { "gunfrmg0", () => GunFRMG0 },
        { "frmg0", () => GunFRMG0 },
        { "guna7", () => GunA7 },
        { "a7", () => GunA7 },
        { "lantern", () => Lantern },
    };

    public static bool TryParse(string input, out ItemType itemType)
    {
        itemType = None;
        if (string.IsNullOrEmpty(input))
            return false;

        string trimmed = input.Trim();
        if (int.TryParse(trimmed, out int id))
        {
            if (id < -1)
                return false;
            itemType = FromInt(id);
            return true;
        }

        if (NamedItems.TryGetValue(trimmed, out Func<ItemType> factory))
        {
            itemType = factory();
            return itemType != None || string.Equals(trimmed, "none", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public bool Equals(ItemType other)
    {
        if (ReferenceEquals(other, null))
            return false;
        if (ReferenceEquals(this, other))
            return true;
        return ToInt() == other.ToInt();
    }

    public override bool Equals(object obj) => obj is ItemType other && Equals(other);

    public override int GetHashCode() => ToInt().GetHashCode();

    public static bool operator ==(ItemType left, ItemType right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (ReferenceEquals(left, null) || ReferenceEquals(right, null))
            return false;
        return left.ToInt() == right.ToInt();
    }

    public static bool operator !=(ItemType left, ItemType right) => !(left == right);

    public override string ToString()
    {
#if SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        return Value.ToString();
#else
        return Value switch
        {
            -1 => "None",
            0 => "KeycardJanitor",
            1 => "KeycardScientist",
            2 => "KeycardScientistMajor",
            3 => "KeycardZoneManager",
            4 => "KeycardGuard",
            5 => "KeycardSeniorGuard",
            6 => "KeycardContainmentEngineer",
            7 => "KeycardNTFLieutenant",
            8 => "KeycardNTFCommander",
            9 => "KeycardFacilityManager",
            10 => "KeycardChaosInsurgency",
            11 => "KeycardO5",
            12 => "Radio",
            13 => "GunCOM15",
            14 => "Medkit",
            15 => "Flashlight",
            16 => "MicroHID",
            17 => "SCP500",
            18 => "SCP207",
            19 => "WeaponManagerTablet",
            20 => "GunE11SR",
            21 => "GunProject90",
            22 => "Ammo556",
            23 => "GunMP7",
            24 => "GunLogicer",
            25 => "GrenadeFrag",
            26 => "GrenadeFlash",
            27 => "Disarmer",
            28 => "Ammo762",
            29 => "Ammo9mm",
            30 => "GunUSP",
            31 => "SCP018",
            32 => "SCP268",
            33 => "Adrenaline",
            34 => "Painkillers",
            35 => "Coin",
            _ => Value.ToString(),
        };
#endif
    }
}
