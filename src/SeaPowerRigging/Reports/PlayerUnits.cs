using System.Collections.Generic;
using SeaPower;

namespace Rats.Rigging;

/// <summary>
/// The player's own units: every unit of the player's task force (ships, submarines, shore units, aircraft in the air), without
/// life rafts. R.A.T.S. Radio Net keeps its own roster with the voices.
/// </summary>
public static class PlayerUnits
{
    public static IEnumerable<ObjectBase> All()
    {
        Taskforce player = Globals._playerTaskforce;
        if (player?._taskforceUnits == null) yield break;
        foreach (ObjectBase unit in player._taskforceUnits)
        {
            if (unit == null || unit.IsDestroyed || !unit.isUnit()) continue;
            if (unit._obp != null && unit._obp._unitRoles.Contains(ObjectBaseParameters.UnitRoles.LifeRaft)) continue;
            yield return unit;
        }
    }

    public static bool IsAir(ObjectBase unit) =>
        unit._type == ObjectBase.ObjectType.Aircraft || unit._type == ObjectBase.ObjectType.Helicopter;

    /// <summary>
    /// Who speaks for the task force when no single unit does (a contact without a known detector, a group of rafts): the first
    /// ship or shore unit still afloat, else any own unit. Radio Net picks its "command voice" the same way.
    /// </summary>
    public static ObjectBase CommandUnit()
    {
        ObjectBase any = null;
        foreach (ObjectBase unit in All())
        {
            any ??= unit;
            if (!IsAir(unit))
                return unit;
        }
        return any;
    }

    /// <summary>The game's ReturnToBase state, which bingo and winchester lead to.</summary>
    public static bool IsRtb(ObjectBase unit)
    {
        if (unit == null || unit.IsDestroyed)
            return false;
        object state = unit.StateMachine?.CurrentState;
        return state is AircraftStates.ReturnToBase || state is HelicopterStates.ReturnToBase;
    }
}
