using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleheartMods;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

/// <summary>Opens the save editor and keeps the copies of saves.</summary>
[BepInPlugin("de.mrkoby07.bhl.saveeditor", "BHL Save Editor", "0.1.1")]
[BepInDependency(Library.Guid, "0.2.0")]
public class SavePlugin : BaseUnityPlugin
{
    private const string When = "yyyy-MM-dd HH.mm.ss";

    public static SavePlugin Me;

    /// <summary>The map shows quests and places as they were when it appeared, so it has to appear again.</summary>
    public bool Reload;

    private static readonly string Folder = Path.Combine(Paths.ConfigPath, "BHL save copies");

    private ConfigEntry<KeyCode> key;
    private ConfigEntry<int> most;
    private SavePanel panel;

    private void Awake()
    {
        Me = this;
        key = Config.Bind("General", "Key", KeyCode.F4, "Opens and closes the save editor.");
        most = Config.Bind("General", "Copies to keep", 50, new ConfigDescription("Before every change, the save editor keeps a copy of the save. When there are more than this, the oldest go.", new AcceptableValueRange<int>(10, 500)));
    }

    private void Update()
    {
        if (Input.GetKeyDown(key.Value)) OpenMenu();
        if (!Reload || panel) return;
        Reload = false;
        StartCoroutine(LoadMap());
    }

    /// <summary>Fades out and loads the map, like the game does it when you come back from somewhere.</summary>
    private static IEnumerator LoadMap()
    {
        var brain = Traverse.Create(FindObjectOfType(AccessTools.TypeByName("MotherBrain_Map")));
        var fader = brain.Field("fader").GetValue<Renderer>();
        brain.Field("fade").SetValue(true);
        brain.Field("fadeSpeed").SetValue(3f);
        while (fader && fader.material.color.a < 1) yield return null;

        // The game takes its black picture along and throws it away in the next scene, but not if that is a map again.
        var kept = (Component)FindObjectOfType(AccessTools.TypeByName("Preserve"));
        var black = kept ? Traverse.Create(kept).Field("fader").GetValue<GameObject>() : null;
        Application.LoadLevel("map");
        yield return null;
        if (black) Destroy(black);
        if (kept) Destroy(kept.gameObject);
    }

    /// <summary>The mod menu calls this for its "Open" button.</summary>
    public void OpenMenu()
    {
        Panel.Toggle<SavePanel>();
        panel = FindObjectOfType<SavePanel>();
    }

    /// <summary>Keeps a copy of a save. Throws if that fails, so that nobody changes a save without one.</summary>
    public void Keep(SaveText save)
    {
        Directory.CreateDirectory(Folder);
        var name = new string(save.HeroName.Where(char.IsLetterOrDigit).Take(30).ToArray());
        var path = Path.Combine(Folder, DateTime.Now.ToString(When) + " level " + save[SaveText.Hero, SaveText.Level] + " " + name + ".txt");
        File.WriteAllText(path, save.ToString());
        foreach (var old in Copies().Skip(most.Value)) File.Delete(old);
    }

    /// <summary>The files of all copies, the newest first. Their names start with the date.</summary>
    public static List<string> Copies()
    {
        return Directory.Exists(Folder) ? Directory.GetFiles(Folder, "????-??-?? ??.??.?? level *.txt").OrderByDescending(f => f, StringComparer.Ordinal).ToList() : new List<string>();
    }

    /// <summary>What to call a copy in the list.</summary>
    public static string Describe(string file)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        var rest = name.Substring(When.Length + 1).Split(new[] { ' ' }, 3);
        DateTime date;
        var time = DateTime.TryParseExact(name.Substring(0, When.Length), When, null, System.Globalization.DateTimeStyles.None, out date) ? date.ToString("MMM d, HH:mm", System.Globalization.CultureInfo.InvariantCulture) : "";
        return time + "   " + (rest.Length > 2 ? rest[2] : "") + ", level " + (rest.Length > 1 ? rest[1] : "?");
    }
}
