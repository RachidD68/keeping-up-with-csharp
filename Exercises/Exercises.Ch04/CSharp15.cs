// Chapter 4 — Evolution of Control Flow — NEW IN C# 15
// ----------------------------------------------------------------
// Exercise: Write a FindFirstBreach(IReadOnlyList<decimal[]>
//   deskExposures, decimal limit) method that scans each desk's
//   hourly exposures in order and returns the (Desk, Hour) of the
//   first exposure above limit, or null if there is none. A
//   negative exposure marks a desk under review: stop looking at
//   that desk and move on to the next one. Use labeled break and
//   continue on the outer loop, with no bool flags.
//
// Hint: Label the outer for loop desks. The review check is
//   continue desks;, and once you've recorded the breach,
//   break desks; ends the scan.
// ----------------------------------------------------------------

namespace KeepUpCs.Exercises.Ch04;

public static class ExposureScan
{
    public static (int Desk, int Hour)? FindFirstBreach(
        IReadOnlyList<decimal[]> deskExposures, decimal limit)
    {
        ArgumentNullException.ThrowIfNull(deskExposures);

        (int Desk, int Hour)? breach = null;

        desks:
        for (var desk = 0; desk < deskExposures.Count; desk++)
        {
            var hours = deskExposures[desk];
            for (var hour = 0; hour < hours.Length; hour++)
            {
                if (hours[hour] < 0m)
                    continue desks;             // desk under review: skip the rest of it

                if (hours[hour] > limit)
                {
                    breach = (desk, hour);
                    break desks;                // first breach wins: stop the whole scan
                }
            }
        }

        return breach;
    }
}

public static class CSharp15Demo
{
    public static void Run()
    {
        Console.WriteLine("Ch04 New in C# 15 — labeled break / continue");
        Console.WriteLine(new string('─', 60));

        const decimal limit = 1_000_000m;

        decimal[][] book =
        [
            [250_000m, 600_000m,   900_000m],   // desk 0: within limit all day
            [400_000m,  -1m,     5_000_000m],   // desk 1: under review, the 5M is never seen
            [700_000m, 1_200_000m, 300_000m],   // desk 2: breaches at hour 1
            [9_000_000m],                       // desk 3: never reached
        ];

        Report("trading book", ExposureScan.FindFirstBreach(book, limit));

        decimal[][] quietBook =
        [
            [100_000m, 200_000m],
            [-1m, 8_000_000m],                  // under review from hour 0
        ];

        Report("quiet book", ExposureScan.FindFirstBreach(quietBook, limit));
    }

    private static void Report(string name, (int Desk, int Hour)? breach) =>
        Console.WriteLine(breach is { } b
            ? $"  {name,-13} → first breach: desk {b.Desk}, hour {b.Hour}"
            : $"  {name,-13} → no breach above the limit");
}
