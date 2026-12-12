using System.Reflection;
using UnityEngine;

namespace Baiye.FusionPower
{
    internal static class FusionSubstanceFactory
    {
        // U59 has no public Anims property. BottleEmptier.StartMeter reads this field
        // directly, and the substances created here aren't in SubstanceTable.BindAnimList.
        private static readonly FieldInfo MeterFiles = typeof(Substance).GetField("anims",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal static Substance Create(string id, Element.State state, Substance template, Color32 tint)
        {
            var result = ModUtil.CreateSubstance(id, state, template.anim, template.material, tint, tint, tint);
            if ((state == Element.State.Gas || state == Element.State.Liquid) &&
                MeterFiles?.FieldType == typeof(KAnimFile[]))
            {
                var files = (KAnimFile[])MeterFiles.GetValue(result);
                if (files == null || files.Length == 0 || ReferenceEquals(files[0], null))
                {
                    var anim = result.anim;
                    if (ReferenceEquals(anim, null))
                    {
                        var fallback = (KAnimFile[])MeterFiles.GetValue(template);
                        if (fallback != null && fallback.Length > 0) anim = fallback[0];
                    }
                    if (!ReferenceEquals(anim, null)) MeterFiles.SetValue(result, new[] { anim });
                    else Debug.LogWarning("[BaiyeFusionPower] Missing bottle meter animation for " + id);
                }
            }
            return result;
        }
    }
}
