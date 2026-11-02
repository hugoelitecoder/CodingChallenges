using System;
using System.Collections.Generic;

class Solution
{
    static void Main(string[] args)
    {
        var mode = Console.ReadLine().Trim();
        var n = int.Parse(Console.ReadLine());
        var players = new List<(string Name, string Hand)>();
        for (var i = 0; i < n; i++)
        {
            var parts = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            players.Add((parts[0], parts[1]));
        }
        var d = int.Parse(Console.ReadLine());
        var words = new List<string>();
        for (var i = 0; i < d; i++)
        {
            words.Add(Console.ReadLine().Trim());
        }

        var winners = AnagramHunt.FindWinners(players, words, mode == "high");
        foreach (var (name, word) in winners)
        {
            Console.WriteLine(name + " " + word);
        }
    }
}

public static class ScrabbleScore
{
    private static readonly int[] _values =
    {
        1, 3, 3, 2, 1, 4, 2, 4, 1, 8, 5, 1, 3,
        1, 1, 3, 10, 1, 1, 1, 1, 4, 4, 8, 4, 10
    };

    public static int Of(string word)
    {
        var sum = 0;
        foreach (var ch in word)
        {
            sum += _values[ch - 'a'];
        }
        return sum;
    }
}

public static class LetterCounts
{
    public static string Key(string word)
    {
        var chars = word.ToCharArray();
        Array.Sort(chars);
        return new string(chars);
    }
}

public static class AnagramHunt
{
    public static List<(string Name, string Word)> FindWinners(
        IReadOnlyList<(string Name, string Hand)> players,
        IEnumerable<string> words,
        bool highWins)
    {
        var best = new Dictionary<string, string>();
        foreach (var word in words)
        {
            var key = LetterCounts.Key(word);
            if (!best.TryGetValue(key, out var cur) || string.CompareOrdinal(word, cur) < 0)
            {
                best[key] = word;
            }
        }

        var picks = new List<(string Name, string Word, int Score)>();
        foreach (var (name, hand) in players)
        {
            if (best.TryGetValue(LetterCounts.Key(hand), out var word))
            {
                picks.Add((name, word, ScrabbleScore.Of(word)));
            }
        }

        var target = highWins ? int.MinValue : int.MaxValue;
        foreach (var pick in picks)
        {
            target = highWins ? Math.Max(target, pick.Score) : Math.Min(target, pick.Score);
        }

        var winners = new List<(string Name, string Word)>();
        foreach (var pick in picks)
        {
            if (pick.Score == target)
            {
                winners.Add((pick.Name, pick.Word));
            }
        }
        return winners;
    }
}
