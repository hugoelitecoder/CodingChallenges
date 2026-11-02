using System;
using System.Linq;
using System.Collections.Generic;

public class Solution
{
    public static void Main(string[] args)
    {
        var header = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToArray();
        var k = header[1];
        var terms = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToArray();
        var sequence = new DecimationSequence<long>(terms.Take((int)header[0]).ToArray());
        Console.WriteLine(sequence.TermAt(k));
    }
}

public class DecimationSequence<T>
{
    private readonly T[] _prefix;

    public DecimationSequence(IReadOnlyList<T> prefix)
    {
        _prefix = prefix.ToArray();
    }

    public T TermAt(long oneBasedIndex)
    {
        return _prefix[PrefixIndexOf(oneBasedIndex)];
    }

    public int PrefixIndexOf(long oneBasedIndex)
    {
        var length = _prefix.Length;
        var period = length + 1L;
        var k = oneBasedIndex;
        while (k > length)
        {
            if (k % period == 0)
            {
                k /= period;
            }
            else
            {
                k -= k / period;
            }
        }
        return (int)(k - 1);
    }
}
