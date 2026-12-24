using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace HoverRacer
{
    /// <summary>
    /// The handling numbers of a CraftTuning as a plain list, so the host of a network race
    /// can give every PC the same ones. Only numbers travel, never the file itself. The
    /// camera and HUD numbers stay each player's own. The order comes from the code, so it
    /// is the same on every PC with the same build.
    /// </summary>
    public static class TuningNumbers
    {
        private static readonly FieldInfo[] Craft = Fields(typeof(CraftTuning)).Where(f => !f.Name.StartsWith("Camera") && !f.Name.StartsWith("Hud")).ToArray();
        private static readonly FieldInfo[] Energy = Fields(typeof(EnergyTuning)).Where(f => f.Name != nameof(EnergyTuning.FovKick)).ToArray();

        private static IEnumerable<FieldInfo> Fields(Type type) => type.GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(float)).OrderBy(f => f.Name, StringComparer.Ordinal);

        public static float[] From(CraftTuning tuning)
        {
            return Craft.Select(f => (float)f.GetValue(tuning)).Concat(Energy.Select(f => (float)f.GetValue(tuning.Energy))).ToArray();
        }

        /// <summary>A copy of a tuning with these handling numbers put in. The tuning itself if the list doesn't fit.</summary>
        public static CraftTuning With(CraftTuning own, float[] numbers)
        {
            if (numbers.Length != Craft.Length + Energy.Length)
            {
                return own;
            }

            var mixed = new CraftTuning();
            foreach (FieldInfo f in typeof(CraftTuning).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => !f.IsInitOnly)) f.SetValue(mixed, f.GetValue(own));
            mixed.Energy.FovKick = own.Energy.FovKick;
            for (int i = 0; i < Craft.Length; i++) Craft[i].SetValue(mixed, numbers[i]);
            for (int i = 0; i < Energy.Length; i++) Energy[i].SetValue(mixed.Energy, numbers[Craft.Length + i]);
            return mixed;
        }
    }
}
