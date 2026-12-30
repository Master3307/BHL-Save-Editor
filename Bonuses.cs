using System;
using System.Collections.Generic;
using BattleheartMods;
using HarmonyLib;
using UnityEngine;

/// <summary>
/// Crit, speed and the like. The game never saves them: it works them out from attributes, skills and equipment, again and
/// again. So what the save editor gives comes on top each time, and is kept in the part of the save that belongs to mods.
/// </summary>
public static class Bonuses
{
    public class Stat
    {
        public string Field, Name, Unit, About;
        public float Each = 1; // what one step in the editor is in the game
        public int Most = 100, Step = 1;
    }

    private const string Percent = "%";

    // The fields of the game are part of the saves. The names are the ones on the character screen.
    public static readonly Stat[] All =
    {
        new Stat { Field = "meleeCritChance", Name = "Crit", Unit = Percent, About = "The chance that a hit with a weapon is a critical one." },
        new Stat { Field = "spellCritChance", Name = "Spell Crit", Unit = Percent, About = "The chance that a spell is a critical one." },
        new Stat { Field = "meleeCritMultiplier", Name = "Crit Effect", Unit = Percent, Each = .01f, Most = 1000, Step = 10, About = "How much more damage a critical hit with a weapon does. The game shows 50% as 0.5x." },
        new Stat { Field = "spellCritMultiplier", Name = "Spell Crit Effect", Unit = Percent, Each = .01f, Most = 1000, Step = 10, About = "How much more damage a critical spell does. The game shows 50% as 0.5x." },
        new Stat { Field = "playerSpeed", Name = "Movement Speed", Unit = Percent, Each = .01f, Most = 200, Step = 5, About = "How much faster you walk." },
        new Stat { Field = "attackSpeed", Name = "Attack Speed", Unit = Percent, Each = .01f, Most = 200, Step = 5, About = "How much faster you hit." },
        new Stat { Field = "cooldownSpeed", Name = "Cooldown Speed", Unit = Percent, Each = .01f, Most = 500, Step = 5, About = "How much sooner you can use a skill again." },
        new Stat { Field = "noCooldown", Name = "No Cooldown", Unit = Percent, About = "The chance that you can use a skill again at once." },
        new Stat { Field = "spellpower", Name = "Spell Power", Unit = "", Most = 9999, Step = 5, About = "Makes spells stronger." },
        new Stat { Field = "maxHealth", Name = "Health", Unit = "", Most = 99999, Step = 50, About = "How much more health you can have." },
        new Stat { Field = "healthRegen", Name = "Regen", Unit = "", Most = 9999, About = "How much health comes back each second." },
        new Stat { Field = "lifeDraining", Name = "Life Drain", Unit = Percent, Each = .01f, About = "How much of the damage you do comes back to you as health." },
        new Stat { Field = "dodgeChance", Name = "Dodge", Unit = Percent, About = "The chance that a hit misses you." },
        new Stat { Field = "bonusGold", Name = "Bonus Gold", Unit = Percent, Each = .01f, Most = 1000, Step = 10, About = "How much more gold you find." },
        new Stat { Field = "bonusXP", Name = "Bonus XP", Unit = Percent, Each = .01f, Most = 1000, Step = 10, About = "How much more experience you get." }
    };

    private static Dictionary<string, int> now = new Dictionary<string, int>();

    public static void Install(Harmony harmony, string mod)
    {
        Library.AddSave(mod, SaveText.BonusId, () => now.Count == 0 ? null : SaveText.Write(now), text => now = SaveText.Read(text));
        harmony.Patch(AccessTools.Method("Database:calculateDerivedStats"), prefix: new HarmonyMethod(typeof(Bonuses), nameof(Before)), postfix: new HarmonyMethod(typeof(Bonuses), nameof(After)));
    }

    private static void Before(float ___health, out float __state)
    {
        __state = ___health;
    }

    private static void After(object __instance, float __state, ref float ___health, float ___maxHealth, bool ___debugMode)
    {
        if (now.Count == 0) return;
        var database = Traverse.Create(__instance);
        foreach (var stat in All)
        {
            int bonus;
            if (!now.TryGetValue(stat.Field, out bonus)) continue;
            // With the game's own test mode on, it leaves this one as it was, and the bonus would add up.
            if (stat.Field == "cooldownSpeed" && ___debugMode) continue;
            var field = database.Field(stat.Field);
            var value = Convert.ToSingle(field.GetValue()) + Mathf.Clamp(bonus, 0, stat.Most) * stat.Each;
            field.SetValue(Convert.ChangeType(value, field.GetValueType()));
        }
        // The game has just cut the health down to what is possible without the bonus.
        ___health = Mathf.Min(__state, database.Field("maxHealth").GetValue<float>());
    }
}
