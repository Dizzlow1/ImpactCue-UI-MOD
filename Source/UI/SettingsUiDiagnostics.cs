using System;
using System.Diagnostics;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class SettingsUiDiagnostics
    {
        internal static bool Enabled => Plugin.DeveloperToolsEnabled != null && Plugin.DeveloperToolsEnabled.Value;

        private static bool _sessionActive;
        private static long _eventStartTicks;
        private static EventType _activeEventType;
        private static int _eventCount;
        private static int _repaintCount;
        private static int _layoutCount;
        private static long _repaintTicksTotal;
        private static long _repaintTicksMax;

        private static float _lastMemorySampleAt = -1f;
        private static long _managedBytesBaseline;
        private static long _managedBytesLatest;
        private static long _managedBytesPeakDelta;
        private static int _gen0Baseline;
        private static int _gen1Baseline;
        private static int _gen2Baseline;

        internal static void ResetSession()
        {
            if (!Enabled)
            {
                _sessionActive = false;
                _eventStartTicks = 0L;
                return;
            }

            _sessionActive = true;
            _eventStartTicks = 0L;
            _activeEventType = EventType.Ignore;
            _eventCount = 0;
            _repaintCount = 0;
            _layoutCount = 0;
            _repaintTicksTotal = 0L;
            _repaintTicksMax = 0L;
            _lastMemorySampleAt = -1f;
            _managedBytesBaseline = GC.GetTotalMemory(false);
            _managedBytesLatest = _managedBytesBaseline;
            _managedBytesPeakDelta = 0L;
            _gen0Baseline = GC.CollectionCount(0);
            _gen1Baseline = GC.CollectionCount(1);
            _gen2Baseline = GC.CollectionCount(2);
        }

        internal static void BeginEvent()
        {
            if (!Enabled)
                return;
            if (!_sessionActive)
                ResetSession();

            var current = Event.current;
            _activeEventType = current != null ? current.type : EventType.Ignore;
            _eventCount++;
            if (_activeEventType == EventType.Repaint)
                _repaintCount++;
            else if (_activeEventType == EventType.Layout)
                _layoutCount++;

            _eventStartTicks = Stopwatch.GetTimestamp();
        }

        internal static void EndEvent()
        {
            if (!Enabled || !_sessionActive)
                return;

            if (_eventStartTicks != 0L && _activeEventType == EventType.Repaint)
            {
                var elapsed = Stopwatch.GetTimestamp() - _eventStartTicks;
                if (elapsed > 0L)
                {
                    _repaintTicksTotal += elapsed;
                    if (elapsed > _repaintTicksMax)
                        _repaintTicksMax = elapsed;
                }
            }

            _eventStartTicks = 0L;
            SampleManagedMemoryIfDue();
        }

        private static void SampleManagedMemoryIfDue()
        {
            var now = Time.realtimeSinceStartup;
            if (_lastMemorySampleAt >= 0f && now - _lastMemorySampleAt < 1f)
                return;

            _lastMemorySampleAt = now;
            _managedBytesLatest = GC.GetTotalMemory(false);
            var delta = _managedBytesLatest - _managedBytesBaseline;
            if (delta > _managedBytesPeakDelta)
                _managedBytesPeakDelta = delta;
        }

        internal static void LogSnapshot()
        {
            if (!Enabled)
                return;
            if (!_sessionActive)
                ResetSession();

            SampleManagedMemoryIfDue();

            var tickToMs = 1000.0 / Stopwatch.Frequency;
            var averageRepaintMs = _repaintCount > 0
                ? (_repaintTicksTotal * tickToMs) / _repaintCount
                : 0.0;
            var maxRepaintMs = _repaintTicksMax * tickToMs;

            Plugin.Log?.LogInfo(
                "ImpactCue F10 UI audit: events=" + _eventCount +
                ", repaint=" + _repaintCount +
                ", layout=" + _layoutCount +
                ", avgRepaintMs=" + averageRepaintMs.ToString("0.###") +
                ", maxRepaintMs=" + maxRepaintMs.ToString("0.###") +
                ", managedNowKB=" + (_managedBytesLatest / 1024L) +
                ", managedPeakDeltaKB=" + (_managedBytesPeakDelta / 1024L) +
                ", GC0=" + (GC.CollectionCount(0) - _gen0Baseline) +
                ", GC1=" + (GC.CollectionCount(1) - _gen1Baseline) +
                ", GC2=" + (GC.CollectionCount(2) - _gen2Baseline));
        }
    }
}
