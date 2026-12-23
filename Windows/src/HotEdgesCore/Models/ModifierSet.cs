using System;
using System.Collections.Generic;

namespace HotEdgesCore
{
    [Flags]
    public enum ModifierSet
    {
        None = 0,
        Win = 1 << 0,
        Ctrl = 1 << 1,
        Alt = 1 << 2,
        Shift = 1 << 3
    }

    public static class ModifierSetExtensions
    {
        public static readonly ModifierSet[] AllModifiers =
        {
            ModifierSet.Ctrl,
            ModifierSet.Alt,
            ModifierSet.Shift,
            ModifierSet.Win
        };

        private static readonly (ModifierSet Flag, string Label, string CompactLabel, string PillLabel)[] ModifierDisplayOrder =
        {
            (ModifierSet.Ctrl, "Ctrl", "Ctrl", "Ctrl"),
            (ModifierSet.Alt, "Alt", "Alt", "Alt"),
            (ModifierSet.Shift, "Shift", "Shift", "Shift"),
            (ModifierSet.Win, "Win", "⊞", "⊞ Win")
        };

        public static string Symbols(this ModifierSet mods) => Format(mods, compact: false);

        public static string CompactSymbols(this ModifierSet mods) => Format(mods, compact: true);

        public static string DisplayString(this ModifierSet mods) =>
            mods == ModifierSet.None ? "키 조합 없음" : mods.Symbols();

        public static string ShortLabel(this ModifierSet mod)
        {
            foreach (var entry in ModifierDisplayOrder)
            {
                if (entry.Flag == mod) return entry.PillLabel;
            }
            return mod.DisplayString();
        }

        private static string Format(ModifierSet mods, bool compact)
        {
            if (mods == ModifierSet.None) return string.Empty;
            var parts = new List<string>(ModifierDisplayOrder.Length);
            foreach (var entry in ModifierDisplayOrder)
            {
                if (mods.HasFlag(entry.Flag))
                {
                    parts.Add(compact ? entry.CompactLabel : entry.Label);
                }
            }
            return string.Join("+", parts);
        }
    }
}
