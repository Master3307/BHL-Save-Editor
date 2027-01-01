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
[BepInPlugin("de.mrkoby07.bhl.saveeditor", "BHL Save Editor", "1.3.0")]
[BepInDependency(Library.Guid, "1.1.0")]
public class SavePlugin : BaseUnityPlugin
{
    private const string When = "yyyy-MM-dd HH.mm.ss";

    public static SavePlugin Me;

    /// <summary>
    /// The character whose save changed while it was played, or 0. The map shows quests and places as they were when it
    /// appeared, so it has to appear again. In a level everybody stands where the old save put them, so that ends too.
    /// </summary>
    public int Reload;

    private static readonly string Folder = Path.Combine(Paths.ConfigPath, "BHL save copies");

    private ConfigEntry<KeyCode> key;
    private ConfigEntry<int> most;
    private SavePanel panel;

    private void Awake()
    {
        Me = this;
        key = Config.Bind("General", "Key", KeyCode.F4, "Opens and closes the save editor.");
        most = Config.Bind("General", "Copies to keep", 50, new ConfigDescription("Before every change, the save editor keeps a copy of the save. When there are more than this, the oldest go.", new AcceptableValueRange<int>(10, 500)));

        Bonuses.Install(new Harmony(Info.Metadata.GUID), Info.Metadata.GUID);
        Library.AddCharacterButton(Info.Metadata.GUID, "edit", Pencil(), OpenFor);
    }

    private void OpenFor(int character)
    {
        OpenMenu();
        if (panel) panel.First = character;
    }

    private static Texture2D Pencil()
    {
        var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        using (var stream = typeof(SavePlugin).Assembly.GetManifestResourceStream("edit.png"))
        {
            var data = new byte[stream.Length];
            stream.Read(data, 0, data.Length);
            picture.LoadImage(data);
        }
        return picture;
    }

    private void Update()
    {
        if (Input.GetKeyDown(key.Value)) OpenMenu();
        if (Reload == 0 || panel) return;
        StartCoroutine(LoadMap(Reload));
        Reload = 0;
    }

    /// <summary>Fades out and loads the map, like the game does it when you come back from somewhere.</summary>
    private static IEnumerator LoadMap(int slot)
    {
        var level = FindObjectOfType(AccessTools.TypeByName("MotherBrain_Ground"));
        if (level)
        {
            var ground = Traverse.Create(level);
            // The window may have been opened from the pause menu, where time stands still.
            ground.Field("paused").SetValue(false);
            ground.Field("pauseScreen").GetValue<Transform>().localPosition = new Vector3(0, 1000, 0);
            Time.timeScale = 1;
            ground.Field("fade").SetValue(true);
            var dark = ground.Field("fader").GetValue<Renderer>();
            while (dark && dark.material.color.a < 1) yield return null;
            var database = ground.Field("DB");
            Load(database, slot);
            database.Field("levelToLoad").SetValue("map");
            database.Field("skillSwapAllowed").SetValue(true);
            Application.LoadLevel("middleman");
            yield break;
        }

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

    public static void Load(Traverse database, int slot)
    {
        database.Method("load", slot).GetValue();
        database.Method("calculateDerivedStats").GetValue();
    }

    /// <summary>The mod menu calls this for its "Open" button.</summary>
    public void OpenMenu()
    {
        if (!FindObjectOfType(AccessTools.TypeByName("MotherBrain_FileIO")) && !Panel.Playing()) return;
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
        Logger.LogInfo("Kept a copy: " + Path.GetFileName(path));
        foreach (var old in Copies().Skip(most.Value)) File.Delete(old);
    }

    public void Log(string text)
    {
        Logger.LogInfo(text);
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
