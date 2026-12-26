using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EFT.InventoryLogic;

namespace Dizzlow.ImpactCue
{
    internal static class ArmorEquipmentReader
    {
        private sealed class SlotAccessor
        {
            internal PropertyInfo Property;
            internal FieldInfo Field;
            internal bool IsCompound;
        }
        private static readonly Dictionary<Type, SlotAccessor> Accessors = new Dictionary<Type, SlotAccessor>();
        private static readonly List<Item> Pending = new List<Item>(32);
        private static readonly HashSet<Item> Visited = new HashSet<Item>();

        internal static void Collect(Item root, List<ArmorComponent> destination)
        {
            Pending.Clear();
            Visited.Clear();
            if (root == null) return;
            Pending.Add(root);
            try
            {
                for (int index = 0; index < Pending.Count; index++)
                {
                    Item item = Pending[index];
                    if (item == null || !Visited.Add(item)) continue;
                    ArmorComponent armor = item.GetItemComponent<ArmorComponent>();
                    if (armor != null) destination.Add(armor);
                    SlotAccessor accessor = Resolve(item.GetType());
                    object value = accessor.Property != null ? accessor.Property.GetValue(item, null)
                        : accessor.Field != null ? accessor.Field.GetValue(item) : null;
                    if (value == null)
                    {
                        if (accessor.IsCompound && accessor.Property == null && accessor.Field == null)
                            throw new MissingMemberException(item.GetType().FullName, "Slots");
                        continue;
                    }
                    IEnumerable slots = value as IEnumerable;
                    if (slots == null) throw new InvalidOperationException("Armor attachment Slots is not enumerable.");
                    foreach (object entry in slots)
                    {
                        if (entry == null) continue;
                        Slot slot = entry as Slot;
                        if (slot == null) throw new InvalidOperationException("Unknown armor attachment slot type: " + entry.GetType().FullName);
                        Item child = slot.ContainedItem;
                        if (child == null || Visited.Contains(child)) continue;
                        if (Pending.Count >= 256) throw new InvalidOperationException("Armor attachment traversal exceeded 256 items.");
                        Pending.Add(child);
                    }
                }
            }
            finally
            {
                Pending.Clear();
                Visited.Clear();
            }
        }

        private static SlotAccessor Resolve(Type type)
        {
            SlotAccessor accessor;
            if (Accessors.TryGetValue(type, out accessor)) return accessor;
            accessor = new SlotAccessor();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (Type current = type; current != null; current = current.BaseType)
            {
                if (current.Name == "CompoundItem") accessor.IsCompound = true;
                if (accessor.Property == null && accessor.Field == null)
                {
                    PropertyInfo property = current.GetProperty("Slots", flags);
                    if (property != null && property.GetIndexParameters().Length == 0 && property.GetGetMethod(true) != null)
                        accessor.Property = property;
                    else accessor.Field = current.GetField("Slots", flags);
                }
            }
            Accessors.Add(type, accessor);
            return accessor;
        }

        internal static void Shutdown()
        {
            Pending.Clear();
            Visited.Clear();
            Accessors.Clear();
        }
    }
}
