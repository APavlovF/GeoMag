namespace GeoMag.Services;

internal class MathService
{
    internal static void ComputeLegendre(double geocentricLatRad, int nMax, Span<double> pCup, Span<double> dPCup)
    {
        Span<double> schmidtQuasiNorm = stackalloc double[WmmCalculator.ArraySize];
        pCup[0] = 1.0;
        dPCup[0] = 0.0;
        double x = Math.Sin(geocentricLatRad);
        double z = Math.Sqrt((1.0 - x) * (1.0 + x));

        // 1. Gauss-normalized associated Legendre functions
        for (int n = 1; n <= nMax; n++)
        {
            for (int m = 0; m <= n; m++)
            {
                int index = n * (n + 1) / 2 + m;
                if (n == m)
                {
                    int index1 = (n - 1) * n / 2 + m - 1;
                    pCup[index] = z * pCup[index1];
                    dPCup[index] = z * dPCup[index1] + x * pCup[index1];
                }
                else if (n == 1 && m == 0)
                {
                    int index1 = (n - 1) * n / 2 + m;
                    pCup[index] = x * pCup[index1];
                    dPCup[index] = x * dPCup[index1] - z * pCup[index1];
                }
                else if (n > 1)
                {
                    int index1 = (n - 2) * (n - 1) / 2 + m;
                    int index2 = (n - 1) * n / 2 + m;
                    if (m > n - 2)
                    {
                        pCup[index] = x * pCup[index2];
                        dPCup[index] = x * dPCup[index2] - z * pCup[index2];
                    }
                    else
                    {
                        double k = (double)((n - 1) * (n - 1) - m * m) / ((2 * n - 1) * (2 * n - 3));
                        pCup[index] = x * pCup[index2] - k * pCup[index1];
                        dPCup[index] = x * dPCup[index2] - z * pCup[index2] - k * dPCup[index1];
                    }
                }
            }
        }

        // 2. Schmidt quasi-normalization ratios
        schmidtQuasiNorm[0] = 1.0;
        for (int n = 1; n <= nMax; n++)
        {
            int index = n * (n + 1) / 2;
            int index1 = (n - 1) * n / 2;
            schmidtQuasiNorm[index] = schmidtQuasiNorm[index1] * (2 * n - 1) / n;

            for (int m = 1; m <= n; m++)
            {
                index = n * (n + 1) / 2 + m;
                index1 = n * (n + 1) / 2 + m - 1;
                schmidtQuasiNorm[index] = schmidtQuasiNorm[index1] *
                                          Math.Sqrt((double)((n - m + 1) * (m == 1 ? 2 : 1)) / (n + m));
            }
        }

        // 3. Apply normalization and flip derivative sign for latitude
        for (int n = 1; n <= nMax; n++)
        {
            for (int m = 0; m <= n; m++)
            {
                int index = n * (n + 1) / 2 + m;
                pCup[index] *= schmidtQuasiNorm[index];
                dPCup[index] = -dPCup[index] * schmidtQuasiNorm[index];
            }
        }
    }

    internal static double NormalizeAngle180(double degrees)
    {
        degrees %= 360.0;
        if (degrees > 180.0) degrees -= 360.0;
        if (degrees < -180.0) degrees += 360.0;
        return degrees;
    }

    internal static double ToDecimalYear(DateTime date)
    {
        int year = date.Year;
        int daysInYear = DateTime.IsLeapYear(year) ? 366 : 365;
        double dayOfYear = date.DayOfYear - 1 + date.TimeOfDay.TotalDays;
        return year + dayOfYear / daysInYear;
    }
}