using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public class Solution
{
    public static void Main(string[] args)
    {
        var header = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
        var side = header[0];
        var squareCount = header[1];
        var targetCount = header[2];
        var squares = new List<Square>();
        for (var i = 0; i < squareCount; i++)
        {
            var values = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
            squares.Add(new Square(values[0], values[1], values[2]));
        }
        var regions = new SquareOutlineRegions(side, squares);
        var output = new StringBuilder();
        for (var i = 0; i < targetCount; i++)
        {
            var target = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
            output.AppendLine(regions.AreaAt(target[0], target[1]).ToString());
        }
        Console.Write(output.ToString());
    }
}

public readonly record struct Square(int X, int Y, int Side)
{
    public int EndX => X + Side;
    public int EndY => Y + Side;
}

public class SquareOutlineRegions
{
    private readonly List<Square> _squares;
    private readonly CompressedAxis _xAxis;
    private readonly CompressedAxis _yAxis;
    private readonly int[,] _region;
    private readonly List<long> _areas = new List<long>();

    public SquareOutlineRegions(int side, IEnumerable<Square> squares)
    {
        _squares = squares.ToList();
        var cutsX = new List<int> { 1, side + 1 };
        var cutsY = new List<int> { 1, side + 1 };
        foreach (var square in _squares)
        {
            cutsX.Add(square.X);
            cutsX.Add(Math.Min(square.EndX, side + 1));
            cutsY.Add(square.Y);
            cutsY.Add(Math.Min(square.EndY, side + 1));
        }
        _xAxis = new CompressedAxis(cutsX);
        _yAxis = new CompressedAxis(cutsY);
        _region = new int[_yAxis.CellCount, _xAxis.CellCount];
        FloodAll();
    }

    public long AreaAt(int x, int y)
    {
        return _areas[_region[_yAxis.CellIndexOf(y), _xAxis.CellIndexOf(x)]];
    }

    private void FloodAll()
    {
        var rows = _yAxis.CellCount;
        var columns = _xAxis.CellCount;
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                _region[row, column] = -1;
            }
        }
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                if (_region[row, column] < 0)
                {
                    _areas.Add(Flood(row, column, _areas.Count));
                }
            }
        }
    }

    private long Flood(int startRow, int startColumn, int id)
    {
        var rows = _yAxis.CellCount;
        var columns = _xAxis.CellCount;
        var area = 0L;
        var stack = new Stack<(int Row, int Column)>();
        _region[startRow, startColumn] = id;
        stack.Push((startRow, startColumn));
        while (stack.Count > 0)
        {
            var (r, c) = stack.Pop();
            area += (long)_xAxis.CellLength(c) * _yAxis.CellLength(r);
            if (c + 1 < columns && _region[r, c + 1] < 0 && !HasVerticalWall(_xAxis.CellStart(c + 1), _yAxis.CellStart(r)))
            {
                _region[r, c + 1] = id;
                stack.Push((r, c + 1));
            }
            if (c > 0 && _region[r, c - 1] < 0 && !HasVerticalWall(_xAxis.CellStart(c), _yAxis.CellStart(r)))
            {
                _region[r, c - 1] = id;
                stack.Push((r, c - 1));
            }
            if (r + 1 < rows && _region[r + 1, c] < 0 && !HasHorizontalWall(_yAxis.CellStart(r + 1), _xAxis.CellStart(c)))
            {
                _region[r + 1, c] = id;
                stack.Push((r + 1, c));
            }
            if (r > 0 && _region[r - 1, c] < 0 && !HasHorizontalWall(_yAxis.CellStart(r), _xAxis.CellStart(c)))
            {
                _region[r - 1, c] = id;
                stack.Push((r - 1, c));
            }
        }
        return area;
    }

    private bool HasVerticalWall(int lineX, int tileY)
    {
        foreach (var square in _squares)
        {
            var inside = tileY >= square.Y && tileY < square.EndY;
            if (inside && (lineX == square.X || lineX == square.EndX))
            {
                return true;
            }
        }
        return false;
    }

    private bool HasHorizontalWall(int lineY, int tileX)
    {
        foreach (var square in _squares)
        {
            var inside = tileX >= square.X && tileX < square.EndX;
            if (inside && (lineY == square.Y || lineY == square.EndY))
            {
                return true;
            }
        }
        return false;
    }
}

public class CompressedAxis
{
    private readonly int[] _cuts;

    public CompressedAxis(IEnumerable<int> cuts)
    {
        _cuts = cuts.Distinct().OrderBy(cut => cut).ToArray();
    }

    public int CellCount => _cuts.Length - 1;

    public int CellStart(int cell)
    {
        return _cuts[cell];
    }

    public int CellLength(int cell)
    {
        return _cuts[cell + 1] - _cuts[cell];
    }

    public int CellIndexOf(int value)
    {
        var index = Array.BinarySearch(_cuts, value);
        if (index < 0)
        {
            index = ~index - 1;
        }
        return Math.Max(0, Math.Min(index, CellCount - 1));
    }
}
