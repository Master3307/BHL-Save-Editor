using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BattleheartMods;

/// <summary>
/// One save: parts split by "~", and most parts are values split by "|". Changes only the values it is asked to,
/// so everything it doesn't know, such as the part of the mods at the end, stays exactly as it was.
/// </summary>
public class SaveText
{
    // The order in which the game writes the parts.
    public const int Places = 0, Items = 1, Hero = 2, Options = 3, UsedSkills = 4, UsedPassives = 5, Quests = 6, Skills = 7, Passives = 8, Name = 9,
        Alive = 10, Robbable = 11, Treasures = 12, Keys = 13, Visited = 14;

    // Inside the part of the hero.
    public const int Level = 0, Gold = 1, Xp = 2, NextLevel = 3, Strength = 4, Dexterity = 5, Skill = 6, Endurance = 7, Intellect = 8, Charisma = 9, SkillSlots = 10, PassiveSlots = 11, Points = 22;

    // Inside the options.
    public const int Arena = 18;

    private const int GameParts = 15, Empty = 999;

    /// <summary>What this mod calls its own value in the save.</summary>
    public const string BonusId = "stats";

    private const string BonusKey = "data/de.mrkoby07.bhl.saveeditor/" + BonusId;

    private string[][] parts;

    public SaveText(string text)
    {
        parts = Split(text);
        // Saves from the first versions of the game lack the last part.
        if (parts.Length < GameParts - 1 || parts[Hero].Length <= Charisma) throw new FormatException("This is not a save.");
    }

    private static string[][] Split(string text)
    {
        return text.Split('~').Select(p => p.Split('|')).ToArray();
    }

    public override string ToString()
    {
        return string.Join("~", parts.Select(p => string.Join("|", p)).ToArray());
    }

    public int Count(int part)
    {
        return part < parts.Length ? parts[part].Length : 0;
    }

    public bool Has(int part, int index)
    {
        return index < Count(part);
    }

    /// <summary>A number out of the save, or 0 if it isn't there.</summary>
    public int this[int part, int index]
    {
        get
        {
            float number;
            return Has(part, index) && float.TryParse(parts[part][index], NumberStyles.Float, CultureInfo.InvariantCulture, out number) ? (int)number : 0;
        }
        set
        {
            if (Has(part, index)) parts[part][index] = value.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The hero's name, which has no "|" of its own.</summary>
    public string HeroName
    {
        get { return string.Join("|", parts[Name]); }
    }

    /// <summary>Sets the level the way the game would have got there, with what comes along: the next step and the slots for skills.</summary>
    public void SetLevel(int level)
    {
        this[Hero, Level] = level;
        this[Hero, Xp] = 0;
        this[Hero, NextLevel] = Needed(level);
        this[Hero, SkillSlots] = Math.Max(this[Hero, SkillSlots], level >= 10 ? 8 : level >= 5 ? 6 : level >= 2 ? 4 : 1);
    }

    /// <summary>The experience that a level takes.</summary>
    public static int Needed(int level)
    {
        var needed = 100;
        for (var l = 2; l <= level; l++) needed += l == 5 ? 400 : l < 5 ? 50 : l <= 7 ? 100 : l <= 10 ? 130 : 140;
        return needed;
    }

    /// <summary>
    /// Teaches a skill and puts it into the first free place, as the game's trainers do: Archery, for example, only opens the
    /// second weapon slot while it is in use. Or takes it away, also from where it is in use.
    /// </summary>
    /// <param name="part">Skills or Passives.</param>
    public void Learn(int part, int index, bool learned)
    {
        this[part, index] = learned ? Math.Max(0, this[part, index]) : -1;
        var used = part == Skills ? UsedSkills : UsedPassives;
        var free = -1;
        for (var i = Count(used) - 1; i >= 0; i--)
        {
            if (this[used, i] == index)
            {
                if (learned) return;
                this[used, i] = Empty;
            }
            // How many places are open is part of the save: it grows with the level.
            if (this[used, i] == Empty && i < this[Hero, part == Skills ? SkillSlots : PassiveSlots]) free = i;
        }
        if (learned && free >= 0) this[used, free] = index;
    }

    /// <summary>What comes on top of a stat that the game works out by itself.</summary>
    public int Bonus(string stat)
    {
        string text;
        int bonus;
        SavePart.Read(ToString()).TryGetValue(BonusKey, out text);
        return Read(text).TryGetValue(stat, out bonus) ? bonus : 0;
    }

    public void SetBonus(string stat, int bonus)
    {
        var values = SavePart.Read(ToString());
        string text;
        values.TryGetValue(BonusKey, out text);
        var all = Read(text);
        all.Remove(stat);
        if (bonus != 0) all[stat] = bonus;
        if (all.Count == 0) values.Remove(BonusKey);
        else values[BonusKey] = Write(all);
        parts = Split(SavePart.Write(ToString(), values));
    }

    /// <summary>Reads "crit=5,speed=10". Leaves out what it doesn't understand, because the save can come from somebody else.</summary>
    public static Dictionary<string, int> Read(string text)
    {
        var found = new Dictionary<string, int>();
        foreach (var pair in (text ?? "").Split(',').Select(p => p.Split('=')))
        {
            int bonus;
            if (pair.Length == 2 && int.TryParse(pair[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out bonus)) found[pair[0]] = bonus;
        }
        return found;
    }

    public static string Write(Dictionary<string, int> bonuses)
    {
        return string.Join(",", bonuses.OrderBy(b => b.Key, StringComparer.Ordinal).Select(b => b.Key + "=" + b.Value.ToString(CultureInfo.InvariantCulture)).ToArray());
    }

    /// <summary>How often a value is in a part.</summary>
    public int Count(int part, int value)
    {
        return Enumerable.Range(0, Count(part)).Count(i => this[part, i] == value);
    }

    public void Replace(int part, int old, int value)
    {
        for (var i = 0; i < Count(part); i++)
            if (this[part, i] == old) this[part, i] = value;
    }

    /// <summary>How many places are marked as just visited. The part says "none", or has two numbers for each place.</summary>
    public int JustVisited
    {
        get { return Count(Visited) / 2; }
    }

    public void ForgetVisits()
    {
        if (Count(Visited) > 0) parts[Visited] = new[] { "none" };
    }
}
