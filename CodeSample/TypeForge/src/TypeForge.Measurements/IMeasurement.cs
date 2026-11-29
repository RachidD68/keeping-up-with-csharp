namespace TypeForge.Theme4_TypeSystem;

// ╔══════════════════════════════════════════════════════════╗
// ║  IMeasurement — compiled for netstandard2.0 on purpose.  ║
// ║  Its helpers are non-virtual static interface members,   ║
// ║  which C# 15 allows on runtimes without DIM support.     ║
// ║  Demonstrated by StaticInterfaceHelpersDemo (TypeForge). ║
// ╚══════════════════════════════════════════════════════════╝

/// <summary>
/// A measurement with a value and a unit symbol. Its helpers are
/// non-virtual static members of the interface itself.
/// </summary>
public interface IMeasurement
{
    /// <summary>Meters in one international foot.</summary>
    const double MetersPerFoot = 0.3048;

    /// <summary>The numeric value.</summary>
    double Value { get; }

    /// <summary>The unit symbol: m, cm, ft or in.</summary>
    string Unit { get; }

    /// <summary>The unit symbols the helpers understand.</summary>
    static IReadOnlyList<string> KnownUnits { get; } = ["m", "cm", "ft", "in"];

    /// <summary>Converts a raw value in <paramref name="unit"/> to meters.</summary>
    static double ToMeters(double value, string unit) => unit switch
    {
        "m" => value,
        "cm" => value / 100,
        "ft" => value * MetersPerFoot,
        "in" => value * MetersPerFoot / 12,
        _ => throw new ArgumentException($"Unknown unit '{unit}'.", nameof(unit)),
    };

    /// <summary>Converts any measurement to meters.</summary>
    static double ToMeters(IMeasurement measurement) =>
        ToMeters(measurement.Value, measurement.Unit);

    /// <summary>Returns the longest measurement, comparing in meters.</summary>
    /// <remarks>
    /// params array rather than params ReadOnlySpan: netstandard2.0 has
    /// no span or range types without the System.Memory package.
    /// </remarks>
    static IMeasurement Longest(params IMeasurement[] measurements)
    {
        if (measurements.Length == 0)
            throw new ArgumentException("At least one measurement is required.", nameof(measurements));

        var longest = measurements[0];
        for (int i = 1; i < measurements.Length; i++)
        {
            if (ToMeters(measurements[i]) > ToMeters(longest))
                longest = measurements[i];
        }
        return longest;
    }
}
