using SeaPower;

namespace Rats.Rigging;

/// <summary>How an attack order is named on screen: the weapon's display name and the target's track number.</summary>
public static class OrderText
{
    public static string Weapon(ObjectBase unit, EngageTask task) =>
        (task._ammunition ?? unit.getAmmunitionByName(task._ammoId))?._ap?._displayedName ?? task._ammoId;

    public static string Target(EngageTask task)
    {
        if (task._targetObject == null)
            return "position";
        int id = task._targetObject.GetMapContactID();
        return id < 0 ? "lost target" : $"Track {id}";     // the game's -1: the player's map no longer has it
    }
}
