using System;
using System.Globalization;
using System.Linq;

namespace StoneshardMP.Net;

// The resistance values the game's enemy inspection card reads, and the defensive stats a real attack on the player
// resolves against (their dodge, protection, block - friendly fire, #79). They change far less often than movement or
// vitals, so PlayerManager sends this profile only when it changes (and to a newcomer).
public sealed record PlayerProfile(float[] Values)
{
    public static readonly string[] ResistanceNames =
    {
        "Fortitude", "Physical_Resistance", "Nature_Resistance", "Magic_Resistance", "Slashing_Resistance",
        "Piercing_Resistance", "Blunt_Resistance", "Rending_Resistance", "Fire_Resistance", "Shock_Resistance",
        "Poison_Resistance", "Caustic_Resistance", "Frost_Resistance", "Arcane_Resistance", "Unholy_Resistance",
        "Sacred_Resistance", "Psionic_Resistance", "Stun_Resistance", "Knockback_Resistance", "Bleeding_Resistance",
        "Pain_Resistance",
    };

    // The defensive stats scr_attack reads from a target to resolve an attack against it (friendly fire): their dodge
    // (EVS), protection (PRR), block power and crit avoidance, and whether they can block at all (can_block - whether
    // they have a shield, the game's own check). Synced so a player's stand-in is hit as the player would be.
    public static readonly string[] CombatStatNames = { "EVS", "PRR", "Block_Power", "Block_PowerMax", "Crit_Avoid", "can_block" };

    /// <summary>Every value in the profile, in the order they're sent: the resistances, then the combat stats.</summary>
    public static readonly string[] AllNames = ResistanceNames.Concat(CombatStatNames).ToArray();

    public static PlayerProfile? Parse(string text)
    {
        string[] fields = text.Split('|');
        if (fields.Length != AllNames.Length)
            return null;
        var values = new float[fields.Length];
        for (int i = 0; i < values.Length; i++)
            if (!float.TryParse(fields[i], NumberStyles.Float, CultureInfo.InvariantCulture, out values[i]))
                return null;
        return new PlayerProfile(values);
    }
}
