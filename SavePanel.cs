using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BattleheartMods;
using HarmonyLib;
using UnityEngine;

/// <summary>
/// The editor. Changes stay in here until "Save changes". On the map and in a level it edits the character that is
/// being played, in the list of characters any of them.
/// </summary>
public class SavePanel : Panel
{
    private const int Potion = 6, Slots = 20;

    private static readonly string[] Tabs = { "Hero", "Quests", "Places", "Skills", "World", "Copies" };

    // The game's own words, because its notes about the quests use them.
    private static readonly string[] States = { "Unavailable", "Available", "Active", "Complete" };

    /// <summary>One line of a tab. Without a control it is a heading.</summary>
    private class Entry
    {
        public string Name, About;
        public Action<Rect> Control;
    }

    /// <summary>The character to begin with in the list of characters, or 0 for the first one.</summary>
    public int First;

    private Traverse database;
    private UnityEngine.Object files, map, level;

    private SaveText save;
    private string before;
    private int slot;
    private List<Entry> entries = new List<Entry>();
    private int tab, scroll;
    private string note, about, typed;
    private Entry typing;

    private bool Changed
    {
        get { return save != null && save.ToString() != before; }
    }

    private void Start()
    {
        Title = "Saves";
        files = Game("MotherBrain_FileIO");
        map = Game("MotherBrain_Map");
        level = Game("MotherBrain_Ground");
        database = Traverse.Create(Game("Database"));
        if (!files) Open(database.Field("activeSaveSlot").GetValue<int>());
        else if (First > 0) Open(First);
        else Step(1);
    }

    /// <summary>Goes to the next character in the list, or the one before.</summary>
    private void Step(int direction)
    {
        for (var i = 1; i <= Slots; i++)
        {
            var next = (slot - 1 + direction * i + Slots * 2) % Slots + 1;
            if (slot == 0 && direction > 0) next = i;
            if (!PlayerPrefs.HasKey("Data" + next)) continue;
            Open(next);
            if (save != null) return;
        }
    }

    private void Open(int number)
    {
        slot = number;
        save = null;
        if (number == 0 || !PlayerPrefs.HasKey("Data" + number)) return;
        try
        {
            save = new SaveText(!files ? Now() : PlayerPrefs.GetString("Data" + number));
            before = save.ToString();
        }
        catch (FormatException)
        {
            save = null;
        }
        Fill();
    }

    /// <summary>The character as it is right now, which can be ahead of its save. The game writes slot 0 only to a field, not to the disk.</summary>
    private string Now()
    {
        var zero = database.Field("slotZero");
        var old = zero.GetValue();
        try
        {
            database.Method("save", 0).GetValue();
            return zero.GetValue<string>();
        }
        finally
        {
            zero.SetValue(old);
        }
    }

    private void Save()
    {
        try
        {
            SavePlugin.Me.Keep(new SaveText(before));
        }
        catch (Exception e)
        {
            if (!(e is IOException) && !(e is UnauthorizedAccessException)) throw;
            note = "Nothing was changed, because no copy of the save could be made. Is the disk full?";
            return;
        }
        before = save.ToString();
        PlayerPrefs.SetString("Data" + slot, before);
        PlayerPrefs.Save();
        // The one being played starts anew from its save, but not under the feet of a hero in a level.
        if (map) SavePlugin.Load(database, slot);
        if (!files) SavePlugin.Me.Reload = slot;
        else Traverse.Create(files).Method("generateSaveSlots", false).GetValue();
        SavePlugin.Me.Log("Saved " + save.HeroName + ", character " + slot);
        note = (level ? "Saved. When you close this window, you are back on the map." : "Saved.") + " How it was before is in \"Copies\".";
        Fill();
    }

    protected override void Update()
    {
        // Escape first leaves the field.
        if (typing != null && Input.GetKeyDown(KeyCode.Escape)) typing = null;
        else base.Update();
    }

    protected override void Draw()
    {
        if (save == null)
        {
            Write(new Rect(60, 64, Width - 120, 450), "There is no saved character yet.", 27, Grey, TextAnchor.MiddleCenter, true);
            return;
        }
        Type();
        for (var i = 0; i < Tabs.Length; i++)
        {
            if (!Tab(new Rect(140 + i * 124, 4, 120, 36), Tabs[i], i % 3, tab == i) || tab == i) continue;
            tab = i;
            scroll = 0;
            note = null;
            Fill();
        }

        about = null;
        Rows(new Rect(34, 66, Width - 68, 448), entries.Count, 56, ref scroll, (i, row) =>
        {
            // A click on one of the lines before can have changed everything.
            if (save == null || i >= entries.Count) return;
            var entry = entries[i];
            if (entry.Control == null)
            {
                Write(row, entry.Name, 25, Gold, TextAnchor.LowerLeft);
                return;
            }
            var place = new Rect(row.x, row.y + 2, row.width, row.height - 5);
            Fill(place, Over(place) ? new Color(.2f, .17f, .13f) : new Color(.12f, .11f, .1f));
            if (Over(place)) about = entry.About;
            Write(new Rect(place.x + 14, place.y, place.width * .62f - 20, place.height), entry.Name, 24, Color.white, TextAnchor.MiddleLeft);
            entry.Control(new Rect(place.x + place.width * .62f, place.y + 4, place.width * .38f - 10, place.height - 8));
        });

        Write(new Rect(40, 548, Width - 390, 140), about ?? note ?? Hint(), 24, Ink, TextAnchor.MiddleLeft, true);
        var changed = Changed;
        if (Button(new Rect(Width - 330, 556, 280, 56), "Save changes", changed, 24, changed)) Save();
        if (Button(new Rect(Width - 330, 624, 280, 56), "Undo changes", false, 24, changed))
        {
            save = new SaveText(before);
            note = "Everything is as it was.";
            Fill();
        }
    }

    private string Hint()
    {
        return tab == 1 || tab == 2 ? "Careful, this gives away the story! Point at a line to read what it does."
            : tab == 5 ? "\"Take\" shows you the save as it was then. It only counts when you save the changes."
            : level ? "Point at a line to read what it does. Saving brings you back to the map."
            : "Point at a line to read what it does.";
    }

    // Everything below fills the tabs.

    private void Fill()
    {
        typing = null;
        entries = new List<Entry>();
        if (save == null) return;
        new Action[] { Hero, Quests, Places, Skills, World, Copies }[tab]();
    }

    private void Hero()
    {
        if (files)
            Add(Clean(save.HeroName), "Whose save to change.", place =>
            {
                var step = Arrows(place);
                Write(new Rect(place.x + 55, place.y, place.width - 110, place.height), "Character", 23, Grey, TextAnchor.MiddleCenter);
                if (step == 0) return;
                if (Changed) note = "Save or undo your changes first.";
                else Step(step);
            });
        Number("Level", SaveText.Hero, SaveText.Level, 1, 99, 1, "Attribute points don't come along, they are further down.", value => save.SetLevel(value));
        Number("Gold", SaveText.Hero, SaveText.Gold, 0, 9999999, 1000, "Click the number to type another one.");
        const string attribute = "The attribute without what your equipment adds.";
        Number("Strength", SaveText.Hero, SaveText.Strength, 1, 999, 1, attribute);
        Number("Dexterity", SaveText.Hero, SaveText.Dexterity, 1, 999, 1, attribute);
        Number("Intellect", SaveText.Hero, SaveText.Intellect, 1, 999, 1, attribute);
        Number("Skill", SaveText.Hero, SaveText.Skill, 1, 999, 1, attribute);
        Number("Endurance", SaveText.Hero, SaveText.Endurance, 1, 999, 1, attribute);
        Number("Charisma", SaveText.Hero, SaveText.Charisma, 1, 999, 1, attribute);
        Number("Attribute points", SaveText.Hero, SaveText.Points, 0, 999, 1, "Points you can still give to attributes. The game gives three with each level.");

        entries.Add(new Entry { Name = "On top of attributes, skills and equipment" });
        foreach (var one in Bonuses.All)
        {
            var stat = one;
            Number(stat.Name, () => save.Bonus(stat.Field), 0, stat.Most, stat.Step, stat.About, value => save.SetBonus(stat.Field, value), "+{0}" + stat.Unit);
        }
    }

    // The game carries the notes of its makers about each quest, so they can be read from there.
    private void Quests()
    {
        var quests = All("quests", "quests");
        for (var i = 0; i < quests.Length && i < save.Count(SaveText.Quests); i++)
        {
            var index = i;
            var name = Regex.Replace(quests[i].Field("questName").GetValue<string>() ?? "", @"^\d+ - ", "").Trim();
            var text = (quests[i].Field("description").GetValue<string>() ?? "").Trim();
            Add(name.Length == 0 ? "Quest " + i : Capital(name), "Note by the game's makers: " + (text.Length == 0 ? "none for this one." : text), place =>
            {
                var state = Mathf.Clamp(save[SaveText.Quests, index], 0, 3);
                var step = Arrows(place);
                Write(new Rect(place.x + 55, place.y, place.width - 110, place.height), States[state], 24, state == 3 ? Green : state == 2 ? Gold : Color.white, TextAnchor.MiddleCenter);
                if (step != 0) save[SaveText.Quests, index] = (state + step + 4) % 4;
            });
        }
    }

    private void Places()
    {
        var zones = All("zones", "zones");
        // The first one stands for all ambushes on the road.
        for (var i = 1; i < zones.Length && i * 2 + 1 < save.Count(SaveText.Places); i++)
        {
            var index = i * 2;
            Add(zones[i].Field("Name").GetValue<string>(), "Whether the place is on your map, and whether you have been there.", place =>
            {
                var state = save[SaveText.Places, index] == 0 ? 0 : save[SaveText.Places, index + 1] == 0 ? 1 : 2;
                var step = Arrows(place);
                Write(new Rect(place.x + 55, place.y, place.width - 110, place.height), new[] { "Hidden", "Found", "Visited" }[state], 24, state == 2 ? Green : state == 1 ? Gold : Color.white, TextAnchor.MiddleCenter);
                if (step == 0) return;
                state = (state + step + 3) % 3;
                save[SaveText.Places, index] = state > 0 ? 1 : 0;
                save[SaveText.Places, index + 1] = state > 1 ? 1 : 0;
            });
        }
    }

    private void Skills()
    {
        foreach (var part in new[] { SaveText.Skills, SaveText.Passives })
        {
            var skills = All(part == SaveText.Skills ? "skills" : "passives");
            foreach (var kind in Enumerable.Range(0, Math.Min(skills.Length, save.Count(part))).Where(i => part == SaveText.Passives || i != Potion)
                .GroupBy(i => skills[i].Field("category").GetValue().ToString()).OrderBy(g => g.Key))
            {
                entries.Add(new Entry { Name = Capital(kind.Key) + (part == SaveText.Skills ? "" : ", passive") });
                foreach (var i in kind)
                {
                    var index = i;
                    var where = part;
                    Add(skills[i].Field("skillName").GetValue<string>(), "A learned skill goes into the first free place. If all are taken, choose it in the character screen.", place =>
                    {
                        var learned = save[where, index] >= 0;
                        if (Button(place, learned ? "Learned" : "Not learned", learned, 23)) save.Learn(where, index, !learned);
                    });
                }
            }
        }
    }

    private void World()
    {
        Reset("Treasures you took", () => save.Count(SaveText.Treasures, 0), "Put back", "Things that lie around in the world and are there only once.", () => save.Replace(SaveText.Treasures, 0, 1));
        Reset("People who died", () => save.Count(SaveText.Alive, 0), "Bring back", "People who died stay dead, unless you bring them back here. Their quests stay as they are.", () => save.Replace(SaveText.Alive, 0, 1));
        Reset("People you robbed", () => save.Count(SaveText.Robbable, 0), "Fill pockets", "You can rob everybody only once. After this, once more.", () => save.Replace(SaveText.Robbable, 0, 1));
        Reset("Places you just cleared", () => save.JustVisited, "Open again", "Some places need a while until you can go there again.", save.ForgetVisits);
        if (save.Has(SaveText.Options, SaveText.Arena)) Number("Arena record", SaveText.Options, SaveText.Arena, 0, 999, 1, "The highest round you reached in the Arena of Madness.");

        entries.Add(new Entry { Name = "Keys" });
        var keys = All("keyData", "Data").Select(k => k.Field("keyName").GetValue<string>()).ToArray();
        for (var i = 0; i < keys.Length && i < save.Count(SaveText.Keys); i++)
        {
            // Most of the list is one name over and over: room the game never used.
            if (keys.Count(k => k == keys[i]) > 5) continue;
            var index = i;
            var same = Enumerable.Range(0, i + 1).Count(k => keys[k] == keys[index]);
            Add(keys[i] + (keys.Count(k => k == keys[index]) > 1 ? " " + same : ""), "Whether you have this key.", place =>
            {
                var have = save[SaveText.Keys, index] == 1;
                if (Button(place, have ? "You have it" : "You don't have it", have, 23)) save[SaveText.Keys, index] = have ? 0 : 1;
            });
        }

        entries.Add(new Entry { Name = "For all characters" });
        Add("New Game+", "Lets you start again with your skills. The game allows it once you have finished the story. This counts at once.", place =>
        {
            var on = PlayerPrefs.GetInt("NG+") == 1;
            if (!Button(place, on ? "On" : "Off", on, 23)) return;
            PlayerPrefs.SetInt("NG+", on ? 0 : 1);
            PlayerPrefs.Save();
        });
    }

    private void Copies()
    {
        Add("This character as it is now", "Keeps a copy that you can come back to.", place =>
        {
            if (!Button(place, "Keep a copy", false, 23)) return;
            SavePlugin.Me.Keep(new SaveText(before));
            Fill();
            note = "There is a new copy.";
        });
        string doomed = null; // clicked once on "Delete"
        foreach (var path in SavePlugin.Copies())
        {
            var file = path;
            Add(SavePlugin.Describe(file), "\"Take\" puts it in the place of " + Clean(save.HeroName) + ". \"Delete\" removes it for good.", place =>
            {
                var half = (place.width - 10) / 2;
                if (Button(new Rect(place.x + half + 10, place.y, half, place.height), doomed == file ? "Really?" : "Delete", doomed == file, 23))
                {
                    if (doomed != file)
                    {
                        doomed = file;
                        note = "Click again to delete this copy for good. Your characters stay as they are.";
                        return;
                    }
                    try
                    {
                        File.Delete(file);
                        note = "The copy is gone.";
                    }
                    catch (Exception e)
                    {
                        if (!(e is IOException) && !(e is UnauthorizedAccessException)) throw;
                        note = "This copy can't be deleted.";
                    }
                    Fill();
                    return;
                }
                if (!Button(new Rect(place.x, place.y, half, place.height), "Take", false, 23)) return;
                doomed = null;
                try
                {
                    save = new SaveText(File.ReadAllText(file));
                    note = Changed ? "Click \"Save changes\" to make it count." : "This is the same as now.";
                }
                catch (Exception e)
                {
                    if (!(e is IOException) && !(e is UnauthorizedAccessException) && !(e is FormatException)) throw;
                    note = "This copy can't be read.";
                }
            });
        }
    }

    private void Add(string name, string text, Action<Rect> control)
    {
        entries.Add(new Entry { Name = name, About = text, Control = control });
    }

    private void Reset(string name, Func<int> count, string button, string text, Action reset)
    {
        Add(name, text, place =>
        {
            var number = count();
            Write(new Rect(place.x, place.y, 80, place.height), number.ToString(), 24, Color.white, TextAnchor.MiddleCenter);
            if (Button(new Rect(place.x + 90, place.y, place.width - 90, place.height), button, false, 23, number > 0)) reset();
        });
    }

    /// <summary>A number with an arrow at each end. A click on the number itself allows typing.</summary>
    private void Number(string name, int part, int index, int least, int most, int step, string text, Action<int> set = null)
    {
        Number(name, () => save[part, index], least, most, step, text, set ?? (value => save[part, index] = value), "{0}");
    }

    private void Number(string name, Func<int> get, int least, int most, int step, string text, Action<int> set, string look)
    {
        Entry entry = null;
        entry = new Entry
        {
            Name = name,
            About = text,
            Control = place =>
            {
                var now = get();
                var clicked = Arrows(place) * step;
                var middle = new Rect(place.x + 56, place.y, place.width - 112, place.height);
                var number = now + clicked;
                if (typing == entry)
                {
                    Button(middle, typed + (Time.unscaledTime % 1 < .5f ? "_" : " "), true, 24);
                    if (!int.TryParse(typed, out number)) number = now;
                }
                else if (Button(middle, string.Format(look, now), false, 24))
                {
                    typing = entry;
                    typed = "";
                }
                if (number == now) return;
                set(Mathf.Clamp(number, least, most));
            }
        };
        entries.Add(entry);
    }

    // Takes the keys while a number is typed. A click anywhere ends it.
    private void Type()
    {
        var now = Event.current;
        if (typing == null) return;
        if (now.type == EventType.MouseDown) typing = null;
        if (now.type != EventType.KeyDown) return;
        if (now.keyCode == KeyCode.Return || now.keyCode == KeyCode.KeypadEnter) typing = null;
        else if (now.keyCode == KeyCode.Backspace) typed = typed.Substring(0, Math.Max(0, typed.Length - 1));
        else if (now.character >= '0' && now.character <= '9' && typed.Length < 7) typed += now.character;
        now.Use();
    }

    private Traverse[] All(params string[] path)
    {
        var at = database;
        foreach (var field in path) at = at.Field(field);
        return ((Array)at.GetValue()).Cast<object>().Select(Traverse.Create).ToArray();
    }

    private static string Capital(string text)
    {
        return text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text.Substring(1);
    }

    // The game's text field leaves an invisible character at the end of names.
    private static string Clean(string name)
    {
        return new string(name.Where(c => c != '\u200b').ToArray());
    }
}
