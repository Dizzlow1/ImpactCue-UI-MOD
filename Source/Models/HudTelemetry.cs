using EFT;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal enum CompassMarkerKind
    {
        Extract,
        Transit,
        Quest,
        Airdrop,
        Btr,
        Train
    }

    internal enum CompassMarkerState
    {
        Unknown,
        Open,
        Conditional,
        Closed,
        Friendly,
        Hostile
    }

    internal enum GrenadeHudIconKind
    {
        Frag,
        SmokeGas
    }

    internal sealed class BtrPassengerHudSnapshot
    {
        internal bool Valid;
        internal EPlayerBtrState PlayerState = EPlayerBtrState.Outside;
        internal int SideId = -1;
        internal int PlaceId = -1;
        internal bool LeftSeat0Occupied;
        internal bool LeftSeat1Occupied;
        internal bool RightSeat0Occupied;
        internal bool RightSeat1Occupied;
        internal int PassengerCount;
        internal EBtrState VehicleState = EBtrState.Stop;
        internal EVehicleRouteState RouteState = EVehicleRouteState.OnDepot;
        internal EVehicleMoveDirection MoveDirection = EVehicleMoveDirection.Forward;
        internal float CurrentSpeed;
        internal float MoveSpeed;
        internal int TimeToEndPause;
        internal float LastUpdatedRealtime = -1f;

        internal void Reset()
        {
            Valid = false;
            PlayerState = EPlayerBtrState.Outside;
            SideId = -1;
            PlaceId = -1;
            LeftSeat0Occupied = false;
            LeftSeat1Occupied = false;
            RightSeat0Occupied = false;
            RightSeat1Occupied = false;
            PassengerCount = 0;
            VehicleState = EBtrState.Stop;
            RouteState = EVehicleRouteState.OnDepot;
            MoveDirection = EVehicleMoveDirection.Forward;
            CurrentSpeed = 0f;
            MoveSpeed = 0f;
            TimeToEndPause = 0;
            LastUpdatedRealtime = -1f;
        }
    }

    internal struct MagazineHudRecord
    {
        internal int Ammo;
        internal int Capacity;
        internal string ItemId;
        internal string TemplateId;

        internal float Fill01
        {
            get
            {
                if (Capacity <= 0)
                    return 0f;
                return Mathf.Clamp01((float)Ammo / Capacity);
            }
        }
    }

    internal sealed class HudTelemetrySnapshot
    {
        internal bool Valid;
        internal bool IsScav;
        internal float HealthCurrent;
        internal float HealthMaximum;
        internal float EnergyCurrent;
        internal float EnergyMaximum;
        internal float HydrationCurrent;
        internal float HydrationMaximum;
        internal float StaminaCurrent;
        internal float StaminaMaximum;
        internal bool HoldingBreath;
        internal float OxygenCurrent;
        internal float OxygenMaximum;
        internal float WeightKg;
        internal bool WeaponValid;
        internal int MagazineAmmo;
        internal int MagazineCapacity;
        internal int ChamberAmmo;
        internal int ReserveAmmo;
        internal int GrenadeCount;
        internal string GrenadeLabel = string.Empty;
        internal GrenadeHudIconKind GrenadeIconKind = GrenadeHudIconKind.Frag;
        internal string WeaponName = string.Empty;
        internal string CurrentHeldItemName = string.Empty;
        internal string CurrentHeldItemTemplateId = string.Empty;
        internal string AmmoLabel = string.Empty;
        internal string FireMode = string.Empty;
        internal float Heading;
        internal Vector3 PlayerPosition;
    }

    internal sealed class CompassMarkerRecord
    {
        internal CompassMarkerKind Kind;
        internal string Name = string.Empty;
        internal Vector3 Position;
        internal bool Eligible;
        internal CompassMarkerState State;

        internal object RuntimeSource;
        internal int CachedDistanceMeters = int.MinValue;
        internal string CachedDistanceText = string.Empty;
        internal int CachedVerticalMeters = int.MinValue;
        internal int CachedVerticalDirection;
        internal string CachedVerticalText = string.Empty;
        internal string CachedName38Source = string.Empty;
        internal string CachedName38Text = string.Empty;
        internal string CachedName32Source = string.Empty;
        internal string CachedName32Text = string.Empty;
        internal string CachedMarkerKey = string.Empty;
    }
}
