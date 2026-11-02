using System;
using System.Linq;
using System.Collections.Generic;

public class Solution
{
    public static void Main(string[] args)
    {
        Console.ReadLine();
        var carts = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        var actions = (Console.ReadLine() ?? string.Empty).Trim();
        var lines = new BalancedLines(carts);
        var possible = lines.TryApply(actions);
        Console.WriteLine(possible ? string.Join(" ", lines.Counts) : "IMPOSSIBLE");
    }
}

public class BalancedLines
{
    public const char TAKE = 'T';
    public const char RETURN = 'R';

    private readonly int[] _counts;

    public BalancedLines(IEnumerable<int> counts)
    {
        _counts = counts.ToArray();
    }

    public IReadOnlyList<int> Counts => _counts;

    public bool TryApply(string actions)
    {
        foreach (var action in actions)
        {
            if (action == TAKE && !TryTake())
            {
                return false;
            }
            if (action == RETURN)
            {
                Return();
            }
        }
        return true;
    }

    public bool TryTake()
    {
        var longest = 0;
        for (var i = 1; i < _counts.Length; i++)
        {
            if (_counts[i] > _counts[longest])
            {
                longest = i;
            }
        }
        if (_counts[longest] == 0)
        {
            return false;
        }
        _counts[longest]--;
        return true;
    }

    public void Return()
    {
        var shortest = _counts.Length - 1;
        for (var i = _counts.Length - 2; i >= 0; i--)
        {
            if (_counts[i] < _counts[shortest])
            {
                shortest = i;
            }
        }
        _counts[shortest]++;
    }
}
