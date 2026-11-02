using System;
using System.Linq;
using System.Collections.Generic;

public class Solution
{
    public static void Main(string[] args)
    {
        Console.ReadLine();
        var target = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var deck = UnderDownDeal.InitialOrderFor(target);
        Console.WriteLine(string.Join(" ", deck));
    }
}

public static class UnderDownDeal
{
    public static T[] InitialOrderFor<T>(IReadOnlyList<T> dealtOrder, int cardsMovedUnder = 1)
    {
        var count = dealtOrder.Count;
        var positions = new LinkedList<int>(Enumerable.Range(0, count));
        var deck = new T[count];
        var dealt = 0;
        while (positions.Count > 0)
        {
            deck[positions.First.Value] = dealtOrder[dealt];
            dealt++;
            positions.RemoveFirst();
            for (var i = 0; i < cardsMovedUnder && positions.Count > 0; i++)
            {
                var next = positions.First.Value;
                positions.RemoveFirst();
                positions.AddLast(next);
            }
        }
        return deck;
    }
}
