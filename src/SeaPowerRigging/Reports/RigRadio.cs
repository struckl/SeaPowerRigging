using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;

namespace Rats.Rigging;

/// <summary>
/// A report mod's link to R.A.T.S. Radio (<c>Rig.Mod.Radio</c>). No reference to Radio's DLL: the mod loads and runs the same
/// without it.
/// - Radio Net speaks the mod's reports (<see cref="Say(object, string, int?)"/>) and reads which features run (<see cref="Announce"/>).
/// - Radio 1.x, before Radio Net, has these features built in: the mod then stands down (<see cref="Runs"/>).
/// </summary>
public sealed class RigRadio
{
    private const string RadioConfig = "dev.sewerlabs.seapowerradio.cfg";

    private static bool oldRadio;
    private static volatile bool lookAgain = true;
    private static bool watching;

    private readonly RigMod mod;
    private bool stoodDown;

    internal RigRadio(RigMod mod)
    {
        this.mod = mod;
    }

    /// <summary>False while R.A.T.S. Radio 1.x is loaded; the first time it is seen, the mod stands down (log and Keel's report).</summary>
    public bool Runs
    {
        get
        {
            if (!OldRadio)
                return true;
            if (!stoodDown)
            {
                stoodDown = true;
                mod.StandDown("R.A.T.S. Radio 1.x is on and has this feature itself, so this mod does nothing. " +
                              "Update to R.A.T.S. Radio Net to use it.");
            }
            return false;
        }
    }

    /// <summary>
    /// A start step (the last argument of Rig.Start), so it runs only after every required hook went on: adds the feature to
    /// <c>rats.commandtools.features</c>, which Radio Net reads.
    /// </summary>
    public void Announce(string feature)
    {
        Watch();
        RatsBus.AddFeature(feature);
        mod.Log.Info($"Hooks: {mod.Hooks.Summary()}; announced: {feature}");
        _ = Runs;
    }

    /// <summary>One phrase of Radio Net's catalog with an optional number (null = none). True if Radio Net queued it.</summary>
    public bool Say(object unit, string phrase, int? number) => Say(unit, new[] { (phrase, number) });

    /// <summary>
    /// Several phrases in one call ("track 7034, hostile" + "identified by ESM"). Radio Net picks the unit's voice and pins the
    /// messages raised for that unit in this same frame until the call was spoken: raise the message first, then say.
    /// Without Radio Net (or without the key in its catalog) nothing is spoken and the message stands alone.
    /// </summary>
    public bool Say(object unit, IList<(string phrase, int? number)> parts)
    {
        if (!(AppDomain.CurrentDomain.GetData(RatsBus.RadioSayKey) is Func<object, string[], int[], bool> say) || parts.Count == 0)
            return false;
        string[] phrases = parts.Select(p => p.phrase).ToArray();
        int[] numbers = parts.Select(p => p.number ?? -1).ToArray();
        try { return say(unit, phrases, numbers); }
        catch (Exception ex)
        {
            mod.Log.Debug($"[radio] say {string.Join("+", phrases)} failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>First start only: takes over the player's R.A.T.S. Radio 1.x values for this feature (Radio's file is only read).</summary>
    public void ImportSettings(ConfigFile file, params (string section, string key, ConfigEntryBase entry)[] fromRadio) =>
        mod.Settings.ImportOnce(file, Path.Combine(Paths.ConfigPath, RadioConfig), "R.A.T.S. Radio", fromRadio);

    // Told by the DLL, never by rats.radio.version: Keel starts mods in the player's list order, so a Radio Net that starts
    // after this mod has no key yet and would be taken for the old Radio.
    private static bool OldRadio
    {
        get
        {
            if (lookAgain)
            {
                lookAgain = false;
                oldRadio = oldRadio || AppDomain.CurrentDomain.GetAssemblies().Any(IsOldRadio);
            }
            return oldRadio;
        }
    }

    private static void Watch()
    {
        if (watching)
            return;
        watching = true;
        // Only a mark: the DLL is still being loaded here, the next question looks at it.
        AppDomain.CurrentDomain.AssemblyLoad += (_, e) =>
        {
            if (IsRadio(e.LoadedAssembly))
                lookAgain = true;
        };
    }

    private static bool IsRadio(Assembly a) => a.GetName().Name is "SeaPowerRadio" or "SeaPowerRadioFlat";

    // Radio Net has its own RatsBus class; no Radio 1.x has one. Radio Net must never rename it.
    private static bool IsOldRadio(Assembly a) => IsRadio(a) && a.GetType("SeaPowerRadio.RatsBus") == null;
}
