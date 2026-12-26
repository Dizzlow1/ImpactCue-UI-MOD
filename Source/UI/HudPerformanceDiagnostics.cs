using System;
using System.Diagnostics;

namespace Dizzlow.ImpactCue
{
    internal static class HudPerformanceDiagnostics
    {
        internal enum Metric
        {
            HudDrawTotal,
            RaidLocation,
            Crosshair,
            HitMarker,
            ArmorHitIcon,
            KillEffect,
            FloatingDamage,
            KillFeed,
            TacticalHud,
            CurrentWeapon,
            MagazineHud,
            ArmorCondition,
            StaminaHud,
            RaidCompass,
            BtrPassenger,
            HudEditorOverlays,
            TelemetryUpdate,
            FikaUpdate,
            LowAmmoWarningUpdate,
            ArmorZoneUpdate,
            FactionDiscoveryUpdate,
            Count
        }

        private const int MetricCount = (int)Metric.Count;
        private static readonly long[] Calls = new long[MetricCount];
        private static readonly long[] TotalTicks = new long[MetricCount];
        private static readonly long[] MaxTicks = new long[MetricCount];
        private static readonly long[] TotalAllocatedBytes = new long[MetricCount];
        private static readonly long[] MaxAllocatedBytes = new long[MetricCount];
        private static bool _allocationCounterAvailable;
        private static long _baselineManagedBytes;
        private static int _gen0Baseline;
        private static int _gen1Baseline;
        private static int _gen2Baseline;
        private static bool _initialized;

        internal static bool Enabled => Plugin.DeveloperToolsEnabled != null && Plugin.DeveloperToolsEnabled.Value;

        internal static void Reset()
        {
            Array.Clear(Calls, 0, Calls.Length);
            Array.Clear(TotalTicks, 0, TotalTicks.Length);
            Array.Clear(MaxTicks, 0, MaxTicks.Length);
            Array.Clear(TotalAllocatedBytes, 0, TotalAllocatedBytes.Length);
            Array.Clear(MaxAllocatedBytes, 0, MaxAllocatedBytes.Length);
            _initialized = false;
            _allocationCounterAvailable = false;
            if (!Enabled)
                return;

            _baselineManagedBytes = GC.GetTotalMemory(false);
            _gen0Baseline = GC.CollectionCount(0);
            _gen1Baseline = GC.CollectionCount(1);
            _gen2Baseline = GC.CollectionCount(2);
            try
            {
                GC.GetAllocatedBytesForCurrentThread();
                _allocationCounterAvailable = true;
            }
            catch (NotSupportedException) { }
            catch (MissingMethodException) { }
            _initialized = true;
        }

        internal static Sample MeasureDraw(Metric metric)
        {
            if (!Enabled)
                return default;
            var current = UnityEngine.Event.current;
            if (current == null || current.type != UnityEngine.EventType.Repaint)
                return default;
            return Start(metric);
        }

        internal static Sample MeasureUpdate(Metric metric)
        {
            return Enabled ? Start(metric) : default;
        }

        private static Sample Start(Metric metric)
        {
            if (!_initialized)
                Reset();
            var id = (int)metric;
            if (id < 0 || id >= MetricCount)
                return default;

            long initialAllocated = 0L;
            if (_allocationCounterAvailable)
            {
                try { initialAllocated = GC.GetAllocatedBytesForCurrentThread(); }
                catch (NotSupportedException) { _allocationCounterAvailable = false; }
                catch (MissingMethodException) { _allocationCounterAvailable = false; }
            }
            return new Sample(id + 1, Stopwatch.GetTimestamp(), initialAllocated, _allocationCounterAvailable);
        }

        internal readonly struct Sample : IDisposable
        {
            private readonly int _idPlusOne;
            private readonly long _startTicks;
            private readonly long _startAllocated;
            private readonly bool _trackAllocated;

            internal Sample(int idPlusOne, long startTicks, long startAllocated, bool trackAllocated)
            {
                _idPlusOne = idPlusOne;
                _startTicks = startTicks;
                _startAllocated = startAllocated;
                _trackAllocated = trackAllocated;
            }

            public void Dispose()
            {
                if (_idPlusOne == 0)
                    return;
                var elapsed = Stopwatch.GetTimestamp() - _startTicks;
                if (elapsed < 0L)
                    elapsed = 0L;
                var id = _idPlusOne - 1;
                Calls[id]++;
                TotalTicks[id] += elapsed;
                if (elapsed > MaxTicks[id])
                    MaxTicks[id] = elapsed;

                if (!_trackAllocated || !_allocationCounterAvailable)
                    return;
                try
                {
                    var delta = GC.GetAllocatedBytesForCurrentThread() - _startAllocated;
                    if (delta < 0L)
                        return;
                    TotalAllocatedBytes[id] += delta;
                    if (delta > MaxAllocatedBytes[id])
                        MaxAllocatedBytes[id] = delta;
                }
                catch (NotSupportedException) { _allocationCounterAvailable = false; }
                catch (MissingMethodException) { _allocationCounterAvailable = false; }
            }
        }

        internal static void LogSnapshot()
        {
            if (!Enabled)
                return;
            if (!_initialized)
                Reset();

            var tickToMs = 1000.0 / Stopwatch.Frequency;
            Plugin.Log?.LogInfo("ImpactCue HUD performance audit (DEV, since last Developer Tools enable/reset): " +
                "allocCounter=" + (_allocationCounterAvailable ? "managed thread bytes" : "unavailable") +
                ", managedDeltaKB=" + ((GC.GetTotalMemory(false) - _baselineManagedBytes) / 1024L) +
                ", GC0=" + (GC.CollectionCount(0) - _gen0Baseline) +
                ", GC1=" + (GC.CollectionCount(1) - _gen1Baseline) +
                ", GC2=" + (GC.CollectionCount(2) - _gen2Baseline));

            for (int i = 0; i < MetricCount; i++)
            {
                var count = Calls[i];
                if (count == 0L)
                    continue;
                var avgMs = (TotalTicks[i] * tickToMs) / count;
                var maxMs = MaxTicks[i] * tickToMs;
                var allocation = _allocationCounterAvailable
                    ? ", avgManagedAllocBytes=" + (TotalAllocatedBytes[i] / count) +
                      ", maxManagedAllocBytes=" + MaxAllocatedBytes[i]
                    : ", managedAllocBytes=unavailable";
                Plugin.Log?.LogInfo("  HUDPerf " + ((Metric)i) +
                    ": calls=" + count +
                    ", avgMs=" + avgMs.ToString("0.###") +
                    ", maxMs=" + maxMs.ToString("0.###") + allocation);
            }
        }
    }
}
