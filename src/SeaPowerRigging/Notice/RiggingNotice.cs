using System;
using System.Collections;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace Rats.Rigging.Notice;

/// <summary>
/// The R.A.T.S. mods carry a built-in copy of Rigging for a while, so they run without its Workshop item. Once per game start, on
/// the settled main menu, a game message box says so while the item is not there or not switched on:
/// - Get Rigging: subscribes to the item, waits for Steam to download it, switches it on in the game's mod list. No restart: the
///   built-in copy runs this time, the item takes over at the next start.
/// - Not now: nothing changes, the box comes again at the next start.
/// - Don't show this again: the box's middle button, used as a tick. Ticked, the box stays away until the next Rigging update.
/// Every step is caught: a game build whose UI differs only loses the box. The model is the Anchor Chain 1.3 switch offer.
/// </summary>
internal sealed class RiggingNotice : MonoBehaviour
{
    private const string TickOff = "[ ] Don't show this again";
    private const string TickOn = "[x] Don't show this again";

    private const string OfferText =
        "Your R.A.T.S. mods will need one more Workshop item: R.A.T.S. Rigging.\n\n" +
        "• It is just a code library: the code the R.A.T.S. mods share\n" +
        "• Nothing is broken, they still run without it for now\n" +
        "• \"Get Rigging\" adds it and switches it on, no restart needed";

    private static bool begun;

    // The version the player ticked the box for; the box stays away while it is the running version.
    private static ConfigEntry<string> hiddenFor;

    private readonly MenuBox box = new MenuBox(RigCore.Name, RigCore.Log);
    private readonly WorkshopItem item = new WorkshopItem(RigCore.WorkshopItem, RigCore.Name);

    private static RigLog Log => RigCore.Log;

    /// <summary>Called from Rigging's entry point. Never throws.</summary>
    internal static void Begin()
    {
        if (begun)
            return;
        begun = true;
        try
        {
            if (RigCore.WorkshopItem == 0)
            {
                Log.Info("No Workshop item is named for this build: no notice.");
                return;
            }
            hiddenFor = new ConfigFile(Path.Combine(Paths.ConfigPath, RigCore.Guid + ".cfg"), true).Bind("Notice", "Hidden for version", "",
                "The Rigging version the notice was switched off for with \"Don't show this again\". Empty: shown at every start while the item is missing.");
            if (hiddenFor.Value == RigCore.Version)
            {
                Log.Info("The notice is switched off for this version (Notice > Hidden for version in Rigging's config).");
                return;
            }
            var host = new GameObject("SeaPowerRigging.Notice");
            DontDestroyOnLoad(host);
            host.AddComponent<RiggingNotice>();
        }
        catch (Exception e)
        {
            Log.Warn($"No notice: {e.Message}");
        }
    }

    private void Start() => StartCoroutine(NoticeWhenMenuIsUp());

    private IEnumerator NoticeWhenMenuIsUp()
    {
        // The settled main menu: after the load screen and its questions, so the box does not land behind them.
        float stable = 0f;
        while (stable < 2f)
        {
            stable = box.CanOpen ? stable + Time.unscaledDeltaTime : 0f;
            yield return null;
        }
        try
        {
            string state = item.State();
            if (state == WorkshopItem.StateOn)
            {
                Log.Info("Rigging's Workshop item is subscribed and switched on: no notice.");
                Destroy(gameObject);
                yield break;
            }
            // The game's message box has three buttons and no check box: the middle one is the tick, its label says whether it is set.
            box.Show(OfferText,
                new MenuBox.Button("Get Rigging", GetRigging),
                new MenuBox.Button("Not now", () => Log.Info("Not now: the built-in copies run this time.")),
                new MenuBox.Button(TickLabel(), ToggleTick, keepsOpen: true));
            Log.Info($"Notice shown: the Workshop item is {state}.");
        }
        catch (Exception e)
        {
            Log.Warn($"The notice could not be shown: {e.Message}");
        }
    }

    private static string TickLabel() => hiddenFor.Value == RigCore.Version ? TickOn : TickOff;

    // Saved at once (BepInEx writes the file when the value is set), so closing the box with its X counts too. The box stays open.
    private void ToggleTick()
    {
        hiddenFor.Value = hiddenFor.Value == RigCore.Version ? "" : RigCore.Version;
        Log.Info(hiddenFor.Value == RigCore.Version ? "Ticked: the notice stays away until the next Rigging update." : "Tick taken off: the notice comes again at the next start.");
        box.SetMiddleLabel(TickLabel());
    }

    private void GetRigging()
    {
        Log.Info("Get Rigging: getting the Workshop item.");
        // First in the list: Rigging holds no game data, and the mods that need it then sit below it (the loader warns about the other order).
        StartCoroutine(WorkshopItem.Get(new[] { item }, box, Log, first: true, Done));
    }

    private void Done(WorkshopItem.Result result)
    {
        if (result.Cancelled)
            return;
        if (result.Failed == null)
        {
            box.Show("R.A.T.S. Rigging is switched on.\n\n• No restart needed: your mods run on their built-in copy this time\n• The item takes over at the next start",
                new MenuBox.Button("OK"));
            return;
        }
        Log.Warn($"Rigging was not {(result.Downloaded ? "switched on" : "downloaded")}: {result.Failure}.");
        box.Show((result.Downloaded
                ? $"R.A.T.S. Rigging is downloaded but could not be switched on ({result.Failure}).\n\n• Switch it on in the Mods menu\n"
                : $"Steam did not finish downloading R.A.T.S. Rigging ({result.Failure}).\n\n• Subscribe to it on its Workshop page and switch it on in the Mods menu\n") +
            "• Your mods keep running on their built-in copy meanwhile",
            new MenuBox.Button("Open the Workshop page", item.OpenPage), new MenuBox.Button("Close"));
    }
}
