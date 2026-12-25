namespace Wavelength.Core.Composition;

internal static class Smoother
{
    /// <summary>Breite des Filters bei 100 %, als Anteil an der Gesamtlänge.</summary>
    private const double MaxSigmaFraction = 0.025;

    /// <summary>Gauß-Glättung ohne zeitlichen Versatz; an den Rändern wird das Filter neu gewichtet.</summary>
    public static double[] Smooth(double[] values, double percent)
    {
        var strength = Math.Clamp(percent, 0, 100) / 100;
        var sigma = strength * Math.Max(1.5, values.Length * MaxSigmaFraction);
        if (sigma < 0.2)
        {
            return values;
        }

        var radius = (int)Math.Ceiling(sigma * 3);
        var kernel = Enumerable.Range(0, radius + 1)
            .Select(offset => Math.Exp(-offset * offset / (2 * sigma * sigma)))
            .ToArray();
        var result = new double[values.Length];

        for (var i = 0; i < values.Length; i++)
        {
            var sum = 0.0;
            var weight = 0.0;
            for (var j = Math.Max(0, i - radius); j <= Math.Min(values.Length - 1, i + radius); j++)
            {
                var factor = kernel[Math.Abs(i - j)];
                sum += values[j] * factor;
                weight += factor;
            }

            result[i] = sum / weight;
        }

        return result;
    }
}
