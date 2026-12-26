using System;
using EFT.Quests;

namespace Dizzlow.ImpactCue
{

    internal static class QuestConditionResolver
    {
        internal sealed class Context
        {
            internal Func<string, bool> EmitZone;
            internal Func<string[], bool> EmitQuestItems;
            internal Func<string, bool> EmitExit;
            internal Func<Condition, bool> IsComplete;
            internal Func<Condition, bool> IsVisible;
            internal Func<Condition, bool> EmitCompatibilityFallback;
        }

        internal static bool Resolve(Condition condition, Context context, int depth = 0)
        {
            if (condition == null || context == null || depth > 8)
                return false;

            if (context.IsComplete != null && context.IsComplete(condition))
                return false;
            if (context.IsVisible != null && !context.IsVisible(condition))
                return false;

            switch (condition)
            {
                case ConditionZone zone:
                    return context.EmitZone != null && context.EmitZone(zone.zoneId);

                case ConditionLaunchFlare flare:
                    return context.EmitZone != null && context.EmitZone(flare.zoneID);

                case ConditionVisitPlace visit:
                    return context.EmitZone != null && context.EmitZone(visit.target);

                case ConditionInZone inZone:
                {
                    var added = false;
                    if (inZone.zoneIds == null || context.EmitZone == null)
                        return false;

                    for (var i = 0; i < inZone.zoneIds.Length; i++)
                    {
                        var zoneId = inZone.zoneIds[i];
                        if (!string.IsNullOrWhiteSpace(zoneId))
                            added |= context.EmitZone(zoneId);
                    }
                    return added;
                }

                case ConditionFindItem findItem:
                    return findItem.target != null && findItem.target.Length > 0 &&
                           context.EmitQuestItems != null && context.EmitQuestItems(findItem.target);

                case ConditionExitName exit:
                    return !string.IsNullOrWhiteSpace(exit.exitName) &&
                           context.EmitExit != null && context.EmitExit(exit.exitName);

                case ConditionCounterCreator counter:
                {
                    var added = false;
                    var nested = counter.Conditions;
                    if (nested == null)
                        return false;

                    foreach (var child in nested)
                    {
                        if (child != null)
                            added |= Resolve(child, context, depth + 1);
                    }
                    return added;
                }

                default:
                    return context.EmitCompatibilityFallback != null &&
                           context.EmitCompatibilityFallback(condition);
            }
        }
    }
}
