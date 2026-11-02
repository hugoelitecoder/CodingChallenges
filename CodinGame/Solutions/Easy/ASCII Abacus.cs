using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public class Solution
{
    public static void Main(string[] args)
    {
        var rows = new string[SorobanReader.ROWS];
        for (var i = 0; i < SorobanReader.ROWS; i++)
        {
            rows[i] = Console.ReadLine() ?? string.Empty;
        }
        var reading = SorobanReader.Read(rows);
        Console.WriteLine(DecimalDigits.Simplify(reading.Digits, reading.UnitIndex));
    }
}

public readonly record struct SorobanReading(int[] Digits, int UnitIndex);

public static class SorobanReader
{
    public const int ROWS = 11;
    private const int COLUMNS = 13;
    private const int FIRST_COLUMN_X = 5;
    private const int COLUMN_SPACING = 4;
    private const int TOP_BEAD_DOWN_ROW = 3;
    private const int DOT_ROW = 4;
    private const int FIRST_BOTTOM_ROW = 5;
    private const int LAST_BOTTOM_ROW = 9;

    public static SorobanReading Read(string[] rows)
    {
        var dotX = rows[DOT_ROW].IndexOf('.');
        var dotColumn = 0;
        for (var column = 0; column < COLUMNS; column++)
        {
            var x = FIRST_COLUMN_X + column * COLUMN_SPACING;
            if (Math.Abs(x - dotX) < Math.Abs(FIRST_COLUMN_X + dotColumn * COLUMN_SPACING - dotX))
            {
                dotColumn = column;
            }
        }
        var digits = new int[COLUMNS];
        for (var column = 0; column < COLUMNS; column++)
        {
            var x = FIRST_COLUMN_X + column * COLUMN_SPACING;
            var value = CharAt(rows[TOP_BEAD_DOWN_ROW], x - 1) == '<' ? 5 : 0;
            for (var row = FIRST_BOTTOM_ROW; row <= LAST_BOTTOM_ROW; row++)
            {
                if (CharAt(rows[row], x - 1) != '<')
                {
                    value += row - FIRST_BOTTOM_ROW;
                    break;
                }
            }
            digits[column] = value;
        }
        return new SorobanReading(digits, dotColumn);
    }

    private static char CharAt(string row, int index)
    {
        return index >= 0 && index < row.Length ? row[index] : ' ';
    }
}

public static class DecimalDigits
{
    public static string Simplify(IReadOnlyList<int> digits, int unitIndex)
    {
        var integerPart = string.Concat(digits.Take(unitIndex + 1)).TrimStart('0');
        var decimalPart = string.Concat(digits.Skip(unitIndex + 1)).TrimEnd('0');
        if (integerPart.Length == 0)
        {
            integerPart = "0";
        }
        return decimalPart.Length == 0 ? integerPart : integerPart + "." + decimalPart;
    }
}
