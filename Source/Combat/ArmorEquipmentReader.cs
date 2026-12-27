using System;
using System.Collections.Generic;
using EFT.InventoryLogic;

namespace Dizzlow.ImpactCue;

internal static class ArmorEquipmentReader
{
    private static readonly List<Item> Pending = new(32);
    private static readonly HashSet<IntPtr> Visited = new();

    internal static void Collect(Item root, List<ArmorComponent> destination)
    {
        if (RuntimeValue.IsMissing(root)) return;
        try
        {
            Pending.Add(root);
            Visited.Add(root.Pointer);
            for (int index = 0; index < Pending.Count; index++)
            {
                var item = Pending[index];
                var armor = item.GetItemComponent<ArmorComponent>();
                if (armor != null) destination.Add(armor);
                var slots = (item as CompoundItem ?? item.TryCast<CompoundItem>())?.Slots;
                if (slots == null) continue;
                foreach (var slot in slots)
                {
                    var child = slot?.ContainedItem;
                    if (RuntimeValue.IsMissing(child) || !Visited.Add(child.Pointer)) continue;
                    if (Pending.Count >= 256) return;
                    Pending.Add(child);
                }
            }
        }
        finally { Shutdown(); }
    }

    internal static void Shutdown()
    {
        Pending.Clear();
        Visited.Clear();
    }
}
