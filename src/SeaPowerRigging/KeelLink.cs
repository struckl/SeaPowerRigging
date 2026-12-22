using System;
using System.Linq;

namespace Rats.Rigging;

/// <summary>
/// Tells Keel that a mod does nothing for now, so its report and menu card show it (Keel.StandDown, docs/for-mod-authors.md in
/// the Keel repo). By reflection: a Keel older than that call must still start the mod.
/// </summary>
internal static class KeelLink
{
    public static void StandDown(RigMod mod, string reason)
    {
        try
        {
            Type keel = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "SeaPowerKeel")?.GetType("SeaPowerKeel.Keel");
            keel?.GetMethod("StandDown", new[] { typeof(string), typeof(string) })?.Invoke(null, new object[] { mod.Info.Guid, reason });
        }
        catch (Exception ex)
        {
            mod.Log.Warn($"Keel was not told that this mod stands down: {ex.Message}");
        }
    }
}
