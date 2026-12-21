namespace UnityTemplate.Utilities
{
    /// <summary>Formats numbers as English ordinals for dates and anniversaries.</summary>
    public static class DateTimeOrdinals
    {
        /// <summary>Returns 1st, 2nd, 3rd, 4th, 11th, 21st... for positive numbers and the plain number otherwise.</summary>
        public static string ConvertToOrdinalString(int number)
        {
            return number + GetOrdinalSuffix(number);
        }

        /// <summary>Returns the English ordinal suffix of a positive number (st, nd, rd or th), or empty text otherwise.</summary>
        public static string GetOrdinalSuffix(int number)
        {
            if (number <= 0)
            {
                return string.Empty;
            }
            return (number % 100) switch
            {
                11 or 12 or 13 => "th",
                _ => (number % 10) switch
                {
                    1 => "st",
                    2 => "nd",
                    3 => "rd",
                    _ => "th",
                },
            };
        }
    }
}
