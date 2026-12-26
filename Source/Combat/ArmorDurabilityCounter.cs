using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;

namespace Dizzlow.ImpactCue
{
    internal enum FineArmorZone
    {
        Head = 0,
        Throat,
        ThoraxFront,
        StomachFront,
        PelvisFront,
        LeftSide,
        RightSide,
        LeftUpperArm,
        LeftForearm,
        RightUpperArm,
        RightForearm,
        LeftThigh,
        LeftCalf,
        RightThigh,
        RightCalf,
        ThroatBack,
        ThoraxBack,
        StomachBack,
        PelvisBack
    }

    internal static class ArmorDurabilityCounter
    {
        public const int ZoneCount = 19;
        internal static int ReadComponents { get; private set; }
        internal static int UnmappedEntries { get; private set; }
        internal static int InvalidComponents { get; private set; }
        internal static bool Incomplete => UnmappedEntries != 0 || InvalidComponents != 0;

        internal struct ZoneSummary
        {
            public float CurrentDurability;
            public float MaxDurability;

            public bool HasArmor => MaxDurability > 0.01f;

            public float Normalized => MaxDurability > 0.01f ? UnityEngine.Mathf.Clamp01(CurrentDurability / MaxDurability) : 0f;

            public void Add(float current, float maximum)
            {
                CurrentDurability += current;
                MaxDurability += maximum;
            }
        }

        private const EArmorPlateCollider ChestPlateMask =
            EArmorPlateCollider.Plate_Granit_SAPI_chest | EArmorPlateCollider.Plate_Korund_chest;

        private const EArmorPlateCollider BackPlateMask =
            EArmorPlateCollider.Plate_Granit_SAPI_back | EArmorPlateCollider.Plate_6B13_back;

        private const EArmorPlateCollider LeftSidePlateMask =
            EArmorPlateCollider.Plate_Granit_SSAPI_side_left_high
            | EArmorPlateCollider.Plate_Granit_SSAPI_side_left_low
            | EArmorPlateCollider.Plate_Korund_side_left_high
            | EArmorPlateCollider.Plate_Korund_side_left_low;

        private const EArmorPlateCollider RightSidePlateMask =
            EArmorPlateCollider.Plate_Granit_SSAPI_side_right_high
            | EArmorPlateCollider.Plate_Granit_SSAPI_side_right_low
            | EArmorPlateCollider.Plate_Korund_side_right_high
            | EArmorPlateCollider.Plate_Korund_side_right_low;

        private static readonly EquipmentSlot[] HeadSlots =
        {
            EquipmentSlot.Headwear,
            EquipmentSlot.FaceCover,
            EquipmentSlot.Eyewear
        };

        private static readonly EquipmentSlot[] BodySlots =
        {
            EquipmentSlot.TacticalVest,
            EquipmentSlot.ArmorVest
        };

        private static readonly List<ArmorComponent> _componentScratch = new List<ArmorComponent>(32);
        private static readonly HashSet<ArmorComponent> _seen = new HashSet<ArmorComponent>();
        private static readonly bool[] _zoneFlags = new bool[ZoneCount];

        public static void FillSummary(Player player, ZoneSummary[] zones)
        {
            for (int i = 0; i < zones.Length; i++)
            {
                zones[i] = default;
            }

            _seen.Clear();
            ReadComponents = UnmappedEntries = InvalidComponents = 0;
            InventoryEquipment equipment = player?.Inventory?.Equipment;
            if (equipment == null)
            {
                return;
            }

            CollectFromSlots(equipment, HeadSlots, zones);
            CollectFromSlots(equipment, BodySlots, zones);
        }

        private static void CollectFromSlots(
            InventoryEquipment equipment,
            EquipmentSlot[] slots,
            ZoneSummary[] zones)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                _componentScratch.Clear();
                Item containedItem = equipment.GetSlot(slots[i])?.ContainedItem;
                if (containedItem == null)
                {
                    continue;
                }

                ArmorEquipmentReader.Collect(containedItem, _componentScratch);
                for (int j = 0; j < _componentScratch.Count; j++)
                    if (_componentScratch[j] != null && _seen.Add(_componentScratch[j]))
                        AddComponent(_componentScratch[j], zones);
            }
        }

        private static void AddComponent(ArmorComponent armor, ZoneSummary[] zones)
        {
            ReadComponents++;
            if (armor.Repairable == null)
            {
                InvalidComponents++;
                return;
            }

            System.Array.Clear(_zoneFlags, 0, ZoneCount);
            bool any = false;
            bool hasUnmappedEntry = false;

            EArmorPlateCollider plateMask = armor.ArmorPlateCollidersMask;
            if (plateMask != 0)
            {
                if ((plateMask & ~(ChestPlateMask | BackPlateMask | LeftSidePlateMask | RightSidePlateMask)) != 0)
                {
                    UnmappedEntries++;
                    hasUnmappedEntry = true;
                }
                if ((plateMask & ChestPlateMask) != 0)
                {
                    any = _zoneFlags[(int)FineArmorZone.ThoraxFront] = true;
                }

                if ((plateMask & BackPlateMask) != 0)
                {
                    _zoneFlags[(int)FineArmorZone.ThoraxBack] = true;
                    any = _zoneFlags[(int)FineArmorZone.StomachBack] = true;
                }

                if ((plateMask & LeftSidePlateMask) != 0)
                {
                    any = _zoneFlags[(int)FineArmorZone.LeftSide] = true;
                }

                if ((plateMask & RightSidePlateMask) != 0)
                {
                    any = _zoneFlags[(int)FineArmorZone.RightSide] = true;
                }
            }
            else if (armor.ArmorColliders != null)
            {
                foreach (EBodyPartColliderType collider in armor.ArmorColliders)
                {
                    FineArmorZone? zone = MapCollider(collider);
                    if (zone.HasValue)
                    {
                        any = _zoneFlags[(int)zone.Value] = true;
                    }
                    else
                    {
                        UnmappedEntries++;
                        hasUnmappedEntry = true;
                    }
                }
            }

            if (!any)
            {
                if (!hasUnmappedEntry)
                    UnmappedEntries++;
                return;
            }

            float maximum = armor.Repairable.MaxDurability;
            float current = armor.Repairable.Durability;
            if (float.IsNaN(maximum) || float.IsInfinity(maximum) || maximum <= 0f ||
                float.IsNaN(current) || float.IsInfinity(current)) { InvalidComponents++; return; }
            current = UnityEngine.Mathf.Clamp(current, 0f, maximum);
            for (int i = 0; i < ZoneCount; i++)
            {
                if (_zoneFlags[i])
                {
                    zones[i].Add(current, maximum);
                }
            }
        }

        internal static void ReleaseScratch()
        {
            _componentScratch.Clear();
            _seen.Clear();
        }

        private static FineArmorZone? MapCollider(EBodyPartColliderType collider)
        {
            switch (collider)
            {
                case EBodyPartColliderType.HeadCommon:
                case EBodyPartColliderType.ParietalHead:
                case EBodyPartColliderType.BackHead:
                case EBodyPartColliderType.Ears:
                case EBodyPartColliderType.Eyes:
                case EBodyPartColliderType.Jaw:
                    return FineArmorZone.Head;
                case EBodyPartColliderType.NeckFront:
                    return FineArmorZone.Throat;
                case EBodyPartColliderType.NeckBack:
                    return FineArmorZone.ThroatBack;
                case EBodyPartColliderType.RibcageUp:
                    return FineArmorZone.ThoraxFront;
                case EBodyPartColliderType.RibcageLow:
                    return FineArmorZone.StomachFront;
                case EBodyPartColliderType.Pelvis:
                    return FineArmorZone.PelvisFront;
                case EBodyPartColliderType.SpineTop:
                    return FineArmorZone.ThoraxBack;
                case EBodyPartColliderType.SpineDown:
                    return FineArmorZone.StomachBack;
                case EBodyPartColliderType.PelvisBack:
                    return FineArmorZone.PelvisBack;
                case EBodyPartColliderType.LeftSideChestUp:
                case EBodyPartColliderType.LeftSideChestDown:
                    return FineArmorZone.LeftSide;
                case EBodyPartColliderType.RightSideChestUp:
                case EBodyPartColliderType.RightSideChestDown:
                    return FineArmorZone.RightSide;
                case EBodyPartColliderType.LeftUpperArm:
                    return FineArmorZone.LeftUpperArm;
                case EBodyPartColliderType.LeftForearm:
                    return FineArmorZone.LeftForearm;
                case EBodyPartColliderType.RightUpperArm:
                    return FineArmorZone.RightUpperArm;
                case EBodyPartColliderType.RightForearm:
                    return FineArmorZone.RightForearm;
                case EBodyPartColliderType.LeftThigh:
                    return FineArmorZone.LeftThigh;
                case EBodyPartColliderType.LeftCalf:
                    return FineArmorZone.LeftCalf;
                case EBodyPartColliderType.RightThigh:
                    return FineArmorZone.RightThigh;
                case EBodyPartColliderType.RightCalf:
                    return FineArmorZone.RightCalf;
                default:
                    return null;
            }
        }
    }
}
