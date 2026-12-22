using System;
using SeaPower;

namespace Rats.Rigging;

/// <summary>
/// A message bottom right, raised the game's way: <c>MainGameViewModel.RaiseAlert(raising, about, text)</c> turns
/// <c>${Name}</c> into a link to the raising unit and <c>${Target}</c> / <c>${TrackId}</c> into links to the object the
/// message is about. A mod's reports all go through here, so they are raised and logged the same way. <c>Rig.Mod.Messages</c>.
/// </summary>
public sealed class RigMessages
{
    private readonly RigLog log;

    internal RigMessages(RigLog log)
    {
        this.log = log;
    }

    /// <summary>Raise the message: with a unit and an object it is about, with a unit only, or bare.</summary>
    public void Raise(string tag, ObjectBase unit, ObjectBase about, string text)
    {
        try
        {
            var vm = Globals._mainGameViewModel;
            if (vm == null)
                return;
            if (unit != null && about != null)
                vm.RaiseAlert(unit, about, text);
            else if (unit != null)
                vm.RaiseAlert(unit, text);
            else
                vm.RaiseAlert(text);
        }
        catch (Exception ex)
        {
            log.Debug($"[{tag}] alert failed: {ex.Message}");
        }
    }

    /// <summary>Log the message as the player reads it (track number unknown here: "?"), then raise it.</summary>
    public void RaiseLogged(string tag, ObjectBase unit, ObjectBase about, string text, string detail = "")
    {
        log.Info($"[{tag}] {Plain(text, unit, about)}{detail}");
        Raise(tag, unit, about, text);
    }

    private static string Plain(string text, ObjectBase unit, ObjectBase about) =>
        text.Replace("${Name}", unit != null ? unit.getName() : "")
            .Replace("${Target}", about != null ? about.getName() : "")
            .Replace("${TrackId}", "?");
}
