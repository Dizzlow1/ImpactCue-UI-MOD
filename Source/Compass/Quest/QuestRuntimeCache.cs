using System.Collections.Generic;
using EFT;
using EFT.Quests;

namespace Dizzlow.ImpactCue
{

    internal static class QuestRuntimeCache
    {
        internal static bool TryCopyStartedQuests(Player player, List<QuestStatusData> destination, out object sourceCollection)
        {
            sourceCollection = null;
            if (destination == null)
                return false;

            destination.Clear();
            if (player == null)
                return false;

            try
            {
                var controller = player.QuestController;
                var book = controller != null ? controller.Quests : null;
                var quests = book != null ? book._questsData : null;
                if (quests == null)
                    return false;

                sourceCollection = quests;
                foreach (var quest in quests)
                {
                    if (quest == null || quest.Status != EQuestStatus.Started)
                        continue;
                    if (quest.Template == null || quest.Template.Conditions == null)
                        continue;

                    destination.Add(quest);
                }

                return true;
            }
            catch
            {
                destination.Clear();
                sourceCollection = null;
                return false;
            }
        }

        internal static bool TryGetStartedQuestCount(Player player, out int count)
        {
            count = 0;
            if (player == null)
                return false;

            try
            {
                var controller = player.QuestController;
                var book = controller != null ? controller.Quests : null;
                var quests = book != null ? book._questsData : null;
                if (quests == null)
                    return false;

                foreach (var quest in quests)
                {
                    if (quest != null && quest.Status == EQuestStatus.Started)
                        count++;
                }

                return true;
            }
            catch
            {
                count = 0;
                return false;
            }
        }

        internal static bool TryGetFinishConditions(QuestStatusData quest, out IEnumerable<Condition> conditions)
        {
            conditions = null;
            if (quest == null || quest.Template == null || quest.Template.Conditions == null)
                return false;

            try
            {
                if (!quest.Template.Conditions.TryGetValue(EQuestStatus.AvailableForFinish, out var finishConditions) ||
                    finishConditions == null)
                    return false;

                var list = new List<Condition>(finishConditions.Count);
                for (var i = 0; i < finishConditions.Count; i++)
                {
                    var item = finishConditions[i];
                    if (item != null)
                        list.Add(item);
                }

                conditions = list;
                return true;
            }
            catch
            {
                conditions = null;
                return false;
            }
        }

        internal static int FingerprintConditionCompletion(
            Player player,
            QuestStatusData quest,
            IEnumerable<Condition> conditions,
            int maxConditions)
        {
            if (player == null || quest == null || conditions == null || maxConditions <= 0)
                return 0;

            try
            {
                var controller = player.QuestController;
                var book = controller != null ? controller.Quests : null;
                var liveQuest = book != null ? book.GetConditional(quest.Id) : null;

                unchecked
                {
                    var count = 0;
                    var aggregate = 0;
                    foreach (var condition in conditions)
                    {
                        if (condition == null)
                            continue;

                        var complete = false;
                        if (liveQuest != null)
                        {
                            try
                            {
                                complete = liveQuest.IsConditionDone(condition);
                            }
                            catch
                            {
                                complete = quest.CompletedConditions != null &&
                                           quest.CompletedConditions.Contains(condition.id);
                            }
                        }
                        else
                        {
                            complete = quest.CompletedConditions != null &&
                                       quest.CompletedConditions.Contains(condition.id);
                        }

                        var conditionHash = condition.id.GetHashCode();
                        if (complete)
                            conditionHash ^= 0x45D9F3B;

                        aggregate ^= (conditionHash * 397) ^ (conditionHash >> 7);
                        if (++count >= maxConditions)
                            break;
                    }

                    return (count * 486187739) ^ aggregate;
                }
            }
            catch
            {
                return 0;
            }
        }

        internal static bool IsConditionComplete(Player player, QuestStatusData quest, Condition condition)
        {
            if (player == null || quest == null || condition == null)
                return false;

            try
            {
                var controller = player.QuestController;
                var book = controller != null ? controller.Quests : null;
                var liveQuest = book != null ? book.GetConditional(quest.Id) : null;

                // Prefer EFT's current runtime condition state. This correctly handles
                // optional objectives and objectives that can reset during the raid.
                if (liveQuest != null)
                {
                    try
                    {
                        return liveQuest.IsConditionDone(condition);
                    }
                    catch
                    {
                        // Some nested/template-only conditions are not present in the
                        // live progress-checker dictionary. Fall back to persisted IDs.
                    }
                }

                return quest.CompletedConditions != null &&
                       quest.CompletedConditions.Contains(condition.id);
            }
            catch
            {
                return false;
            }
        }

        internal static string ResolveDisplayName(QuestStatusData quest)
        {
            if (quest == null)
                return "QUEST";

            string name = string.Empty;
            try
            {
                if (quest.Template != null)
                {
                    var templateName = quest.Template.Name;
                    if (!string.IsNullOrWhiteSpace(templateName) && !LooksLikeUnresolvedQuestLocaleKey(templateName))
                        name = templateName.Trim();

                    if (string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(quest.Template.NameLocaleKey))
                    {
                        var localized = CombatIntrospection.LocalizeHudText(quest.Template.NameLocaleKey);
                        if (!string.IsNullOrWhiteSpace(localized) && !LooksLikeUnresolvedQuestLocaleKey(localized))
                            name = localized.Trim();
                    }
                }
            }
            catch { }

            if (string.IsNullOrWhiteSpace(name))
            {
                try
                {
                    var localizedId = CombatIntrospection.LocalizeHudText(quest.Id ?? string.Empty);
                    if (!string.IsNullOrWhiteSpace(localizedId) && !LooksLikeUnresolvedQuestLocaleKey(localizedId))
                        name = localizedId.Trim();
                }
                catch { name = string.Empty; }
            }

            return string.IsNullOrWhiteSpace(name) ? "QUEST" : name;
        }

        internal static bool LooksLikeUnresolvedQuestLocaleKey(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return true;

            var trimmed = value.Trim();
            var spaceIndex = trimmed.IndexOf(' ');
            var prefix = spaceIndex > 0 ? trimmed.Substring(0, spaceIndex) : trimmed;
            if (prefix.Length != 24)
                return false;

            for (var i = 0; i < 24; i++)
            {
                if (!System.Uri.IsHexDigit(prefix[i]))
                    return false;
            }

            return spaceIndex < 0 ||
                   trimmed.EndsWith(" name", System.StringComparison.OrdinalIgnoreCase) ||
                   trimmed.EndsWith(" description", System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
