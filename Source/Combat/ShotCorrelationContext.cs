using System;
using System.Collections.Generic;
using System.Threading;
using EFT;

namespace Dizzlow.ImpactCue
{
    internal static class ShotCorrelationContext
    {
        internal readonly struct Context
        {
            internal readonly int Id;
            internal readonly int VictimId;
            internal readonly EBodyPart BodyPart;
            internal readonly EBodyPartColliderType ColliderType;
            internal readonly EArmorPlateCollider ArmorPlateCollider;

            internal Context(int id, int victimId, EBodyPart bodyPart,
                EBodyPartColliderType colliderType, EArmorPlateCollider armorPlateCollider)
            {
                Id = id;
                VictimId = victimId;
                BodyPart = bodyPart;
                ColliderType = colliderType;
                ArmorPlateCollider = armorPlateCollider;
            }
        }

        [ThreadStatic]
        private static List<Context> _stack;

        private static int _nextId;

        private static List<Context> Stack => _stack ??= new List<Context>(4);

        internal static int CurrentId => _stack is { Count: > 0 } ? _stack[^1].Id : 0;

        internal static void Reset()
        {
            _stack?.Clear();
        }

        internal static int Begin(Player victim, EBodyPart bodyPart,
            EBodyPartColliderType colliderType, EArmorPlateCollider armorPlateCollider)
        {
            if (victim == null)
                return 0;

            var id = Interlocked.Increment(ref _nextId);
            if (id <= 0)
            {
                Interlocked.Exchange(ref _nextId, 1);
                id = 1;
            }

            Stack.Add(new Context(
                id,
                victim.GetInstanceID(),
                bodyPart,
                colliderType,
                armorPlateCollider));

            return id;
        }

        internal static bool TryGetCurrent(Player victim, out Context context)
        {
            context = default;
            if (victim == null)
                return false;

            var stack = _stack;
            if (stack == null || stack.Count == 0)
                return false;

            var victimId = victim.GetInstanceID();
            for (var i = stack.Count - 1; i >= 0; i--)
            {
                var candidate = stack[i];
                if (candidate.VictimId != victimId)
                    continue;

                context = candidate;
                return true;
            }

            return false;
        }

        internal static void End(int contextId)
        {
            if (contextId <= 0)
                return;

            var stack = _stack;
            if (stack == null || stack.Count == 0)
                return;

            for (var i = stack.Count - 1; i >= 0; i--)
            {
                if (stack[i].Id != contextId)
                    continue;

                stack.RemoveAt(i);
                return;
            }
        }
    }
}
