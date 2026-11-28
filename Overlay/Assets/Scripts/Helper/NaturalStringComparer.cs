using System.Collections.Generic;

/// <summary>
/// Orders names with numbers by their value, so `2. Captain` comes before `10. Librarian`.
/// Digit runs compare as numbers; other characters compare ignoring case. Same order as the web app's.
/// </summary>
public sealed class NaturalStringComparer : IComparer<string>
{
    public static readonly NaturalStringComparer Instance = new NaturalStringComparer();

    /// <summary>
    /// Compares the names piece by piece: a digit run against a digit run by value, otherwise character by character.
    /// </summary>
    public int Compare(string x, string y)
    {
        if ((x == null) || (y == null))
            return string.CompareOrdinal(x, y);

        var xIndex = 0;
        var yIndex = 0;
        while ((xIndex < x.Length) && (yIndex < y.Length))
        {
            var result = 0;
            if (IsDigit(x[xIndex]) && IsDigit(y[yIndex]))
            {
                result = CompareNumbers(ReadDigits(x, ref xIndex), ReadDigits(y, ref yIndex));
            }
            else
            {
                result = char.ToUpperInvariant(x[xIndex]).CompareTo(char.ToUpperInvariant(y[yIndex]));
                xIndex++;
                yIndex++;
            }

            if (result != 0)
                return result;
        }

        return (x.Length - xIndex).CompareTo(y.Length - yIndex);
    }

    /// <summary>
    /// Returns whether the character is an ASCII digit (0-9), not any Unicode digit.
    /// </summary>
    private static bool IsDigit(char character) => (character >= '0') && (character <= '9');

    /// <summary>
    /// Compares two digit runs by value, without parsing, so any length works: fewer digits is smaller, then digit by digit.
    /// </summary>
    private static int CompareNumbers(string xDigits, string yDigits)
    {
        var xValue = xDigits.TrimStart('0');
        var yValue = yDigits.TrimStart('0');
        var lengthResult = xValue.Length.CompareTo(yValue.Length);

        return (lengthResult != 0)
            ? lengthResult
            : string.CompareOrdinal(xValue, yValue);
    }

    /// <summary>
    /// Reads the digit run starting at the index, and moves the index past it.
    /// </summary>
    private static string ReadDigits(string text, ref int index)
    {
        var start = index;
        while ((index < text.Length) && IsDigit(text[index]))
            index++;

        return text.Substring(start, index - start);
    }
}
