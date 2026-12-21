using System.Collections.Generic;
using Verse;

namespace PEMC;

public enum Element { None, Fire, Frost }

public sealed class ElementalWeaponExtension : DefModExtension
{
    public Element element;
    public float buildupMultiplier = 1f;
    public float burningDamageMultiplier = 1f;
    public float frozenDamageMultiplier = 1f;
    public float igniteMinDamage = -1f;
    public float igniteSize = .3f;
    public float disarmChance;
    public float effectThreshold = .4f;

    public override IEnumerable<string> ConfigErrors()
    {
        if (element is not (Element.Fire or Element.Frost))
            yield return "ElementalWeaponExtension requires element Fire or Frost.";
        if (!float.IsFinite(buildupMultiplier) || buildupMultiplier < 0f)
            yield return "buildupMultiplier must be finite and non-negative.";
        if (!float.IsFinite(burningDamageMultiplier) || burningDamageMultiplier <= 0f)
            yield return "burningDamageMultiplier must be finite and positive.";
        if (!float.IsFinite(frozenDamageMultiplier) || frozenDamageMultiplier <= 0f)
            yield return "frozenDamageMultiplier must be finite and positive.";
        if (!float.IsFinite(igniteMinDamage) || (igniteMinDamage < 0f && igniteMinDamage != -1f))
            yield return "igniteMinDamage must be -1 (disabled) or a non-negative damage amount.";
        if (!float.IsFinite(igniteSize) || igniteSize <= 0f)
            yield return "igniteSize must be finite and positive.";
        if (!(disarmChance is >= 0f and <= 1f))
            yield return "disarmChance must be between 0 and 1.";
        if (!(effectThreshold is >= 0f and <= 1f))
            yield return "effectThreshold must be between 0 and 1.";
    }

    internal float Multiplier(bool burning, float frost)
    {
        float factor = burning ? burningDamageMultiplier : 1f;
        return frost >= effectThreshold ? factor * frozenDamageMultiplier : factor;
    }
}
