using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public class Solution
{
    public static void Main(string[] args)
    {
        var size = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        var height = size[0];
        var width = size[1];
        var energy = new int[height, width];
        for (var y = 0; y < height; y++)
        {
            var row = Console.ReadLine().Trim();
            for (var x = 0; x < width; x++)
            {
                energy[y, x] = row[x] - '0';
            }
        }
        var start = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        var result = SignalCascade.Run(energy, new Point(start[1], start[0]));
        var output = new StringBuilder();
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                output.Append((char)('0' + result[y, x]));
            }
            output.AppendLine();
        }
        Console.Write(output.ToString());
    }
}

public static class SignalCascade
{
    public const int DEFAULT_OVERLOAD_LIMIT = 9;

    public static int[,] Run(int[,] initialEnergy, Point start, int overloadLimit = DEFAULT_OVERLOAD_LIMIT)
    {
        var height = initialEnergy.GetLength(0);
        var width = initialEnergy.GetLength(1);
        var energy = (int[,])initialEnergy.Clone();
        var overloaded = new bool[height, width];
        var signals = new Queue<Point>();
        signals.Enqueue(start);
        while (signals.Count > 0)
        {
            var cell = signals.Dequeue();
            if (overloaded[cell.Y, cell.X])
            {
                continue;
            }
            energy[cell.Y, cell.X]++;
            if (energy[cell.Y, cell.X] <= overloadLimit)
            {
                continue;
            }
            energy[cell.Y, cell.X] = 0;
            overloaded[cell.Y, cell.X] = true;
            foreach (var neighbor in GridNeighbors.Moore(cell, width, height))
            {
                if (!overloaded[neighbor.Y, neighbor.X])
                {
                    signals.Enqueue(neighbor);
                }
            }
        }
        return energy;
    }
}

public static class GridNeighbors
{
    private static readonly Point[] ORTHOGONAL = { new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };
    private static readonly Point[] MOORE = { new(-1, -1), new(0, -1), new(1, -1), new(-1, 0), new(1, 0), new(-1, 1), new(0, 1), new(1, 1) };

    public static IEnumerable<Point> Orthogonal(Point cell, int width, int height)
    {
        return InBounds(cell, ORTHOGONAL, width, height);
    }

    public static IEnumerable<Point> Moore(Point cell, int width, int height)
    {
        return InBounds(cell, MOORE, width, height);
    }

    private static IEnumerable<Point> InBounds(Point cell, Point[] offsets, int width, int height)
    {
        foreach (var offset in offsets)
        {
            var next = cell + offset;
            if (next.X >= 0 && next.X < width && next.Y >= 0 && next.Y < height)
            {
                yield return next;
            }
        }
    }
}

public readonly record struct Point(int X, int Y)
{
    public static Point FromPos(int position, int width) => new(position % width, position / width);
    public int ToPos(int width) => Y * width + X;
    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);
    public static Point operator *(Point p, int scalar) => new(p.X * scalar, p.Y * scalar);
}
