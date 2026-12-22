using System;
using System.Linq;
using SeaPower;

namespace Rats.Rigging;

/// <summary>
/// How R.A.T.S. mods find each other at run time without referencing each other's DLLs: values in the AppDomain, of plain BCL
/// types only, so any mod can read them whatever was loaded first. R.A.T.S. Radio Net has the other side of the first two
/// (its own RatsBus class and docs/rats-bus.md); change nothing here without changing Radio Net in the same round.
/// - <c>rats.commandtools.features</c> (string, comma list, no spaces): the report features that run (queue, links, roles, rtb,
///   whynot, contacts, fuel, sar). The key keeps the name of R.A.T.S. Command Tools, which had them all: Radio Net reads it live.
/// - <c>rats.radio.say</c> (<c>Func&lt;object, string[], int[], bool&gt;</c>): Radio Net's voice, see <see cref="RigRadio.Say(object, string, int?)"/>.
/// - <c>rats.whynot.cleared</c> (<c>Action&lt;object&gt;</c>): Order Queue tells Why Not that the player deleted an order.
/// </summary>
public static class RatsBus
{
    public const string FeaturesKey = "rats.commandtools.features";
    public const string RadioSayKey = "rats.radio.say";
    public const string OrderClearedKey = "rats.whynot.cleared";

    /// <summary>Adds the name to the shared list. Keel starts mods one after the other, so no name is lost.</summary>
    public static void AddFeature(string name)
    {
        string list = AppDomain.CurrentDomain.GetData(FeaturesKey) as string;
        AppDomain.CurrentDomain.SetData(FeaturesKey, string.IsNullOrEmpty(list) ? name : list + "," + name);
    }

    public static bool HasFeature(string name) =>
        (AppDomain.CurrentDomain.GetData(FeaturesKey) as string)?.Split(',').Contains(name) == true;

    /// <summary>Why Not listens: the player deleted this unit's order, so it was not dropped by the game.</summary>
    public static void ListenOrderCleared(Action<ObjectBase> cleared) =>
        AppDomain.CurrentDomain.SetData(OrderClearedKey, (Action<object>)(unit => cleared(unit as ObjectBase)));

    /// <summary>Order Queue tells; without Why Not nobody listens.</summary>
    public static void TellOrderCleared(ObjectBase unit) =>
        (AppDomain.CurrentDomain.GetData(OrderClearedKey) as Action<object>)?.Invoke(unit);
}
