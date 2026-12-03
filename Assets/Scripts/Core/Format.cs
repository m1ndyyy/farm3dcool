using System.Globalization;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Invariant number formatting with spaces as thousands separators.
    /// </summary>
    public static class Format
    {
        public static string Number(int value)
        {
            return value.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
        }

        public static string Money(int value)
        {
            return Number(value) + " руб.";
        }

        public static string Liters(float value)
        {
            return Number(Mathf.RoundToInt(value)) + " л";
        }

        public static string PricePer1000L(float value)
        {
            return Number(Mathf.RoundToInt(value)) + " руб./1000 л";
        }

        public static string Decimal(float value, int digits)
        {
            return value.ToString("F" + Mathf.Clamp(digits, 0, 4), CultureInfo.InvariantCulture);
        }

        public static string Hectares(float squareMeters)
        {
            return Decimal(squareMeters / 10000f, 2).Replace('.', ',') + " га";
        }
    }
}
