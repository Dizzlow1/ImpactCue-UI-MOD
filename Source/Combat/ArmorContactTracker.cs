using System;
using System.Collections.Generic;
using EFT;
using EFT.Ballistics;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class ArmorContactTracker
    {
        private struct Sample
        {
            public int VictimId;
            public int ContextId;
            public EBodyPart BodyPart;
            public EBodyPartColliderType ColliderType;
            public EArmorPlateCollider ArmorPlateCollider;
            public Vector3 HitPoint;
            public float RecordedAt;
            public bool ArmorContact;
        }

        [ThreadStatic]
        private static List<Sample> _samples;

        private const int MaxSamples = 32;
        private const float MaxAgeSeconds = 0.35f;
        private const float ExactPointToleranceSqr = 0.06f * 0.06f;
        private const float ContextlessFallbackAge = 0.025f;
        private const float ContextlessFallbackPointToleranceSqr = 0.30f * 0.30f;

        private static List<Sample> Samples => _samples ??= new List<Sample>(MaxSamples);

        internal static void Reset()
        {
            _samples?.Clear();
            ShotCorrelationContext.Reset();
        }

        internal static void RecordTraversal(Player victim, DamageInfo info,
            EBodyPartColliderType colliderType, EArmorPlateCollider armorPlateCollider,
            bool armorContact)
        {
            if (victim == null || info.Player == null)
                return;

            var samples = Samples;
            var now = Time.unscaledTime;
            Prune(samples, now);

            var contextId = 0;
            var bodyPart = default(EBodyPart);
            if (ShotCorrelationContext.TryGetCurrent(victim, out var context) &&
                context.ColliderType.Equals(colliderType) &&
                context.ArmorPlateCollider.Equals(armorPlateCollider))
            {
                contextId = context.Id;
                bodyPart = context.BodyPart;
            }

            samples.Add(new Sample
            {
                VictimId = victim.GetInstanceID(),
                ContextId = contextId,
                BodyPart = bodyPart,
                ColliderType = colliderType,
                ArmorPlateCollider = armorPlateCollider,
                HitPoint = info.HitPoint,
                RecordedAt = now,
                ArmorContact = armorContact
            });

            if (samples.Count > MaxSamples)
                samples.RemoveRange(0, samples.Count - MaxSamples);
        }

        internal static bool TryConsume(Player victim, DamageInfo info, EBodyPart bodyPart, out bool armorContact)
        {
            armorContact = false;
            if (victim == null)
                return false;

            var samples = _samples;
            if (samples == null || samples.Count == 0)
                return false;

            var now = Time.unscaledTime;
            Prune(samples, now);
            if (samples.Count == 0)
                return false;

            var victimId = victim.GetInstanceID();

            if (ShotCorrelationContext.TryGetCurrent(victim, out var context))
            {
                for (var i = samples.Count - 1; i >= 0; i--)
                {
                    var sample = samples[i];
                    if (sample.VictimId != victimId || sample.ContextId != context.Id)
                        continue;
                    if (sample.BodyPart != bodyPart || sample.BodyPart != context.BodyPart)
                        continue;
                    if (!sample.ColliderType.Equals(context.ColliderType) ||
                        !sample.ArmorPlateCollider.Equals(context.ArmorPlateCollider))
                        continue;

                    armorContact = sample.ArmorContact;
                    samples.RemoveAt(i);
                    return true;
                }

                return false;
            }

            var hitPoint = info.HitPoint;

            var exactCandidateIndex = -1;
            for (var i = samples.Count - 1; i >= 0; i--)
            {
                var sample = samples[i];
                if (sample.VictimId != victimId || sample.ContextId != 0)
                    continue;
                if ((sample.HitPoint - hitPoint).sqrMagnitude > ExactPointToleranceSqr)
                    continue;

                if (exactCandidateIndex >= 0)
                    return false;

                exactCandidateIndex = i;
            }

            if (exactCandidateIndex >= 0)
            {
                armorContact = samples[exactCandidateIndex].ArmorContact;
                samples.RemoveAt(exactCandidateIndex);
                return true;
            }

            var candidateIndex = -1;
            for (var i = samples.Count - 1; i >= 0; i--)
            {
                var sample = samples[i];
                if (sample.VictimId != victimId || sample.ContextId != 0)
                    continue;
                if (now - sample.RecordedAt > ContextlessFallbackAge)
                    continue;
                if ((sample.HitPoint - hitPoint).sqrMagnitude > ContextlessFallbackPointToleranceSqr)
                    continue;

                if (candidateIndex >= 0)
                    return false;

                candidateIndex = i;
            }

            if (candidateIndex < 0)
                return false;

            armorContact = samples[candidateIndex].ArmorContact;
            samples.RemoveAt(candidateIndex);
            return true;
        }

        internal static void DiscardContext(int contextId)
        {
            if (contextId <= 0)
                return;

            var samples = _samples;
            if (samples == null || samples.Count == 0)
                return;

            for (var i = samples.Count - 1; i >= 0; i--)
            {
                if (samples[i].ContextId == contextId)
                    samples.RemoveAt(i);
            }
        }

        private static void Prune(List<Sample> samples, float now)
        {
            var firstFresh = 0;
            while (firstFresh < samples.Count && now - samples[firstFresh].RecordedAt > MaxAgeSeconds)
                firstFresh++;

            if (firstFresh > 0)
                samples.RemoveRange(0, firstFresh);
        }
    }
}
