using System;
using System.Collections.Generic;
using System.Reflection;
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
        private static readonly RaycastHit[] Hits = new RaycastHit[64];
        private static readonly Dictionary<int, ColliderTargetCacheEntry> ColliderTargetCache =
            new Dictionary<int, ColliderTargetCacheEntry>();

        private static Camera _camera;
        private static bool _cameraIsEftGameplayCamera;
        private static float _nextEftCameraRefreshAt;
        private static float _nextScanAt;
        private static bool _cachedEnemy;

        private static bool _cameraReflectionResolved;
        private static PropertyInfo _cameraInstanceProperty;
        private static FieldInfo _cameraInstanceField;
        private static PropertyInfo _eftCameraProperty;
        private static FieldInfo _eftCameraField;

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
            _cameraIsEftGameplayCamera = false;
            _nextEftCameraRefreshAt = 0f;
            _nextScanAt = 0f;
            _cachedEnemy = false;
            ColliderTargetCache.Clear();
        }

        private static bool Evaluate(Vector2 guiCenter)
        {
            var localPlayer = CombatIntrospection.GetLocalPlayer();
            if (localPlayer == null || !CombatIntrospection.IsAlivePlayer(localPlayer))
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

                if (target.IsYourPlayer || ReferenceEquals(target, localPlayer))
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
                ReferenceEquals(cached.Collider, collider))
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

        private static Camera ResolveCamera()
        {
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
            try
            {
                EnsureCameraReflection();

                object instance = null;
                if (_cameraInstanceProperty != null)
                    instance = _cameraInstanceProperty.GetValue(null, null);
                else if (_cameraInstanceField != null)
                    instance = _cameraInstanceField.GetValue(null);

                if (instance == null)
                    return null;

                object cameraValue = null;
                if (_eftCameraProperty != null)
                    cameraValue = _eftCameraProperty.GetValue(instance, null);
                else if (_eftCameraField != null)
                    cameraValue = _eftCameraField.GetValue(instance);

                return cameraValue as Camera;
            }
            catch
            {
                return null;
            }
        }

        private static void EnsureCameraReflection()
        {
            if (_cameraReflectionResolved)
                return;

            _cameraReflectionResolved = true;

            Type cameraClassType = null;
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (var i = 0; i < assemblies.Length && cameraClassType == null; i++)
            {
                var assembly = assemblies[i];
                try
                {
                    cameraClassType = assembly.GetType("EFT.CameraControl.CameraClass", false)
                                      ?? assembly.GetType("CameraClass", false);
                }
                catch
                {
                }
            }

            if (cameraClassType == null)
                return;

            const BindingFlags staticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            const BindingFlags instanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

            _cameraInstanceProperty = cameraClassType.GetProperty("Instance", staticFlags);
            _cameraInstanceField = cameraClassType.GetField("Instance", staticFlags);
            _eftCameraProperty = cameraClassType.GetProperty("Camera", instanceFlags);
            _eftCameraField = cameraClassType.GetField("Camera", instanceFlags);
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
