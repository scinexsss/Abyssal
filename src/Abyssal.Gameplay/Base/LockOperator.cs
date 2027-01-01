using System.Collections.Generic;
using System.Linq;

namespace Abyssal.Gameplay.Base;

/// <summary>
/// Keeps people safe while the water lock changes, and lets them share it. Whoever asks first keeps the
/// lock until they are through, because two people on opposite sides would otherwise undo each other's requests.
/// </summary>
public sealed class LockOperator(WaterLock waterLock)
{
    // Someone who has not needed the lock for this long has changed their plans.
    private const double SecondsToKeep = 2;

    private readonly List<IPerson> _people = [];
    private IPerson? _user;
    private double _secondsSinceUse;

    /// <summary>Whether nobody would be caught in a hatch or drowned.</summary>
    public bool IsSafeToCycle =>
        !_people.Any(person => person.Overlaps(waterLock.InnerHatch) || person.Overlaps(waterLock.OuterHatch)
            || (waterLock.State == WaterLockState.Dry && !person.WearsSuit && person.Overlaps(waterLock.Chamber)));

    /// <summary>Includes someone in the safety checks.</summary>
    public void Watch(IPerson person) => _people.Add(person);

    /// <summary>
    /// Asks for a hatch to be open. Returns true when it is, and otherwise works the lock when that is safe
    /// and nobody else is using it. Keep asking until it is open.
    /// </summary>
    internal bool TryOpen(IPerson person, bool outerHatch)
    {
        // Someone in the chamber cannot step aside, so they go before someone who waits outside it.
        var isUserInside = _user is not null && _user.Overlaps(waterLock.Chamber);
        if (_user is null || (!isUserInside && person.Overlaps(waterLock.Chamber)))
        {
            _user = person;
        }

        if (_user == person)
        {
            _secondsSinceUse = 0;
        }

        if (outerHatch ? waterLock.IsOuterHatchOpen : waterLock.IsInnerHatchOpen)
        {
            return true;
        }

        if (_user == person && IsSafeToCycle)
        {
            waterLock.TryCycle();
        }

        return false;
    }

    internal void Advance(double seconds)
    {
        _secondsSinceUse += seconds;
        if (_secondsSinceUse > SecondsToKeep)
        {
            _user = null;
        }
    }
}
