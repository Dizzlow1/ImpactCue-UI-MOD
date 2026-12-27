using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using EFT;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class CrosshairTargetDetector
    {
        private sealed class ColliderTargetCacheEntry
        {
            internal Collider Collider;
            internal Player Player;
        }

        private const float ScanInterval = 0.05f;
        private const float MaxDistance = 400f;
        private const int ColliderTargetCacheSoftLimit = 512;
        private static readonly Il2CppStructArray<RaycastHit> Hits = new(64);
        private static readonly Dictionary<int, ColliderTargetCacheEntry> ColliderTargetCache =
            new Dictionary<int, ColliderTargetCacheEntry>();

        private static Camera _camera;
        private static bool _cameraIsEftGameplayCamera;
        private static float _nextEftCameraRefreshAt;
        private static float _nextScanAt;
        private static bool _cachedEnemy;

        private static Player.FirearmController _laserOwner;
        private static bool _activeLaser;
        private static float _nextLaserCheck;
        private static float _retryProjectionAt;

        internal static bool IsEnemyUnderCrosshair(Vector2 guiCenter)
        {
            var now = Time.unscaledTime;
            if (now < _nextScanAt)
                return _cachedEnemy;

            _nextScanAt = now + ScanInterval;
            _cachedEnemy = Evaluate(guiCenter);
            return _cachedEnemy;
        }

        internal static void Reset()
        {
            _camera = null;
            _laserOwner = null;
            _activeLaser = false;
            _nextLaserCheck = _retryProjectionAt = 0f;
            _cameraIsEftGameplayCamera = false;
            _nextEftCameraRefreshAt = 0f;
            _nextScanAt = 0f;
            _cachedEnemy = false;
            ColliderTargetCache.Clear();
        }

        private static bool Evaluate(Vector2 guiCenter)
        {
            var localPlayer = CombatIntrospection.GetLocalPlayer();
            if (RuntimeValue.IsMissing(localPlayer) || localPlayer == null || !CombatIntrospection.IsAlivePlayer(localPlayer))
                return false;

            var camera = ResolveCamera();
            if (camera == null || !camera.isActiveAndEnabled)
                return false;

            var screenPoint = new Vector3(guiCenter.x, Screen.height - guiCenter.y, 0f);
            var ray = camera.ScreenPointToRay(screenPoint);
            var count = Physics.RaycastNonAlloc(
                ray,
                Hits,
                MaxDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            if (count <= 0)
                return false;

            if (count >= Hits.Length)
                return false;

            SortHitsByDistance(count);
            var localBifacialTransform = localPlayer.Transform;
            var localTransform = localBifacialTransform != null
                ? localBifacialTransform.Original
                : null;

            for (var i = 0; i < count; i++)
            {
                var collider = Hits[i].collider;
                if (collider == null)
                    continue;

                var hitTransform = collider.transform;
                if (hitTransform == null)
                    continue;

                if (localTransform != null &&
                    (hitTransform == localTransform || hitTransform.IsChildOf(localTransform)))
                {
                    continue;
                }

                var target = ResolveTargetPlayer(collider);
                if (target == null)
                {
                    return false;
                }

                if (target.IsYourPlayer || target == localPlayer)
                    continue;

                if (!CombatIntrospection.IsAlivePlayer(target))
                    return false;

                if (CombatIntrospection.AreSameGroup(localPlayer, target))
                    return false;

                return true;
            }

            return false;
        }

        private static Player ResolveTargetPlayer(Collider collider)
        {
            if (collider == null)
                return null;

            var instanceId = collider.GetInstanceID();
            if (ColliderTargetCache.TryGetValue(instanceId, out var cached) &&
                cached != null &&
                !RuntimeValue.IsMissing(cached.Collider) &&
                cached.Collider == collider &&
                (cached.Player is null || !RuntimeValue.IsMissing(cached.Player)))
            {
                return cached.Player;
            }

            if (ColliderTargetCache.Count >= ColliderTargetCacheSoftLimit)
                ColliderTargetCache.Clear();

            var player = collider.GetComponentInParent<Player>();
            ColliderTargetCache[instanceId] = new ColliderTargetCacheEntry
            {
                Collider = collider,
                Player = player
            };
            return player;
        }

        internal static Camera ResolveCamera()
        {
            if (RuntimeValue.IsMissing(_camera))
                _camera = null;
            if (_camera != null && _camera.isActiveAndEnabled && _cameraIsEftGameplayCamera)
                return _camera;

            var now = Time.unscaledTime;
            if (now >= _nextEftCameraRefreshAt)
            {
                _nextEftCameraRefreshAt = now + 2f;
                var eftCamera = TryResolveEftGameplayCamera();
                if (eftCamera != null && eftCamera.isActiveAndEnabled)
                {
                    _camera = eftCamera;
                    _cameraIsEftGameplayCamera = true;
                    return _camera;
                }
            }

            if (_camera != null && _camera.isActiveAndEnabled)
                return _camera;

            _camera = Camera.main;
            _cameraIsEftGameplayCamera = false;
            if (_camera != null && _camera.isActiveAndEnabled)
                return _camera;

            _camera = null;
            return null;
        }

        private static Camera TryResolveEftGameplayCamera()
        {
            try { return EFT.CameraControl.CameraManager.Instance?.Camera; }
            catch { return null; }
        }

        internal static bool TryMuzzlePoint(Player player, out Vector2 center)
        {
            center = default;
            if (RuntimeValue.IsMissing(player) || player == null || Time.unscaledTime < _retryProjectionAt) return false;
            try
            {
                var hands = player.HandsController;
                if (RuntimeValue.IsMissing(hands)) return false;
                var firearm = hands.TryCast<Player.FirearmController>();
                if (firearm == null || (Plugin.RequireLaser.Value && !LaserOn(player, firearm))) return false;
                var camera = ResolveCamera();
                if (camera == null) return false;
                var origin = firearm.FireportPosition;
                var direction = firearm.WeaponDirection;
                if (direction.sqrMagnitude < 0.001f) return false;
                var ray = new Ray(origin, direction);
                var count = Physics.RaycastNonAlloc(ray, Hits, MaxDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (count >= Hits.Length) return false;
                var distance = MaxDistance;
                var root = player.transform;
                for (var i = 0; i < count; i++)
                {
                    var hit = Hits[i];
                    if (hit.distance >= distance || hit.distance < 0.01f) continue;
                    var target = hit.collider?.transform;
                    if (target == null || target == root || target.IsChildOf(root)) continue;
                    distance = hit.distance;
                }
                var point = camera.WorldToViewportPoint(ray.GetPoint(distance));
                if (!(point.z > 0f && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f)) return false;
                center = new Vector2(point.x * Screen.width, (1f - point.y) * Screen.height);
                return true;
            }
            catch (Exception ex)
            {
                _retryProjectionAt = Time.unscaledTime + 1f;
                Plugin.Debug("Crosshair: " + ex.Message);
                return false;
            }
        }

        private static bool LaserOn(Player player, Player.FirearmController firearm)
        {
            var now = Time.unscaledTime;
            if (_laserOwner == firearm && now < _nextLaserCheck) return _activeLaser;
            _nextLaserCheck = now + 0.15f;
            _laserOwner = firearm;
            _activeLaser = false;
            var weapon = firearm._weaponPrefab;
            if (weapon == null) return false;
            var beams = weapon.GetComponentsInChildren<LaserBeam>(false);
            foreach (var beam in beams)
            {
                if (beam == null || !beam.isActiveAndEnabled) continue;
                if ((Infrared(beam.name) || Infrared(beam.BeamMaterial?.name) || Infrared(beam.PointMaterial?.name)) &&
                    player.NightVisionObserver?.Component?.Togglable?.On != true) continue;
                _activeLaser = true;
                break;
            }
            return _activeLaser;
        }

        private static bool Infrared(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            const StringComparison mode = StringComparison.OrdinalIgnoreCase;
            return name.Contains("infrared", mode) || name.Contains("_ir", mode) || name.Contains(" ir", mode) ||
                   name.StartsWith("ir", mode) || name.Contains("laserir", mode);
        }

        private static void SortHitsByDistance(int count)
        {
            for (var i = 1; i < count; i++)
            {
                var value = Hits[i];
                var j = i - 1;
                while (j >= 0 && Hits[j].distance > value.distance)
                {
                    Hits[j + 1] = Hits[j];
                    j--;
                }
                Hits[j + 1] = value;
            }
        }
    }
}
