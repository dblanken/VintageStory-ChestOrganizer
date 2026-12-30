using System;

namespace ChestOrganizerPerish;

// Most urgent first: what is already spoiling, most spoiled first, and then by time left.
internal readonly record struct Freshness(double SpoiledPercent, double HoursLeft) : IComparable<Freshness> {
    // Rounded in the same steps as the tooltips. Stacks of the same food rarely have exactly the
    // same time left, and only end up next to each other, and so get merged, if they count as equal.
    public static Freshness Create(double transitionLevel, double hoursLeft, double hoursPerDay, double daysPerYear) {
        if (transitionLevel > 0.0) return new(Math.Round(transitionLevel * 100.0), 0.0);

        double hoursPerYear = hoursPerDay * daysPerYear;
        double unit = (hoursLeft >= hoursPerYear) ? hoursPerYear
                    : (hoursLeft >  hoursPerDay)  ? hoursPerDay
                    : 1.0;
        return new(0.0, Math.Round(hoursLeft / unit, 1) * unit);
    }

    public int CompareTo(Freshness other) {
        int res = other.SpoiledPercent.CompareTo(SpoiledPercent);
        return (res != 0) ? res : HoursLeft.CompareTo(other.HoursLeft);
    }
}
