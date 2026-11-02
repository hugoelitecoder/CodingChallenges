using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public class Solution
{
    public static void Main(string[] args)
    {
        var scheme = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(s => s[0]).ToArray();
        var lines = new string[CubeNet.LINES];
        for (var i = 0; i < CubeNet.LINES; i++)
        {
            lines[i] = (Console.ReadLine() ?? string.Empty).TrimEnd();
        }
        var stickers = CubeNet.Parse(lines);
        var restored = CubeStickerRestorer.Restore(scheme, stickers) ?? stickers;
        Console.Write(CubeNet.Format(restored));
    }
}

public static class CubeFaces
{
    public const int COUNT = 6;
    public const int U = 0;
    public const int F = 1;
    public const int R = 2;
    public const int B = 3;
    public const int L = 4;
    public const int D = 5;

    public static readonly Vector3Int[] NORMALS =
    {
        new(0, 1, 0),
        new(0, 0, 1),
        new(1, 0, 0),
        new(0, 0, -1),
        new(-1, 0, 0),
        new(0, -1, 0),
    };

    public static int FaceOf(Vector3Int normal)
    {
        return Array.IndexOf(NORMALS, normal);
    }

    public static Vector3Int Position(int face, int r, int c)
    {
        switch (face)
        {
            case U:
                return new Vector3Int(c - 1, 1, r - 1);
            case F:
                return new Vector3Int(c - 1, 1 - r, 1);
            case R:
                return new Vector3Int(1, 1 - r, 1 - c);
            case B:
                return new Vector3Int(1 - c, 1 - r, -1);
            case L:
                return new Vector3Int(-1, 1 - r, c - 1);
            default:
                return new Vector3Int(c - 1, -1, 1 - r);
        }
    }
}

public static class CubeNet
{
    public const int LINES = 11;
    public const char MISSING = '.';

    public static char[,,] Parse(string[] lines)
    {
        var stickers = new char[CubeFaces.COUNT, 3, 3];
        for (var r = 0; r < 3; r++)
        {
            for (var c = 0; c < 3; c++)
            {
                stickers[CubeFaces.U, r, c] = CharAt(lines[r], c);
                stickers[CubeFaces.D, r, c] = CharAt(lines[8 + r], c);
                stickers[CubeFaces.F, r, c] = CharAt(lines[4 + r], c);
                stickers[CubeFaces.R, r, c] = CharAt(lines[4 + r], 4 + c);
                stickers[CubeFaces.B, r, c] = CharAt(lines[4 + r], 8 + c);
                stickers[CubeFaces.L, r, c] = CharAt(lines[4 + r], 12 + c);
            }
        }
        return stickers;
    }

    public static string Format(char[,,] stickers)
    {
        var output = new StringBuilder();
        for (var r = 0; r < 3; r++)
        {
            output.AppendLine(Row(stickers, CubeFaces.U, r));
        }
        output.AppendLine("---");
        for (var r = 0; r < 3; r++)
        {
            output.AppendLine($"{Row(stickers, CubeFaces.F, r)}|{Row(stickers, CubeFaces.R, r)}|{Row(stickers, CubeFaces.B, r)}|{Row(stickers, CubeFaces.L, r)}");
        }
        output.AppendLine("---");
        for (var r = 0; r < 3; r++)
        {
            output.AppendLine(Row(stickers, CubeFaces.D, r));
        }
        return output.ToString();
    }

    private static char CharAt(string line, int index)
    {
        return index < line.Length ? line[index] : MISSING;
    }

    private static string Row(char[,,] stickers, int face, int r)
    {
        return new string(new[] { stickers[face, r, 0], stickers[face, r, 1], stickers[face, r, 2] });
    }
}

public readonly record struct Facelet(int Face, int R, int C);

public static class CubeStickerRestorer
{
    public static char[,,] Restore(char[] scheme, char[,,] stickers)
    {
        foreach (var centers in CenterCandidates(scheme, stickers))
        {
            var solution = Complete(centers, stickers);
            if (solution != null)
            {
                return solution;
            }
        }
        return null;
    }

    private static IEnumerable<char[]> CenterCandidates(char[] scheme, char[,,] stickers)
    {
        var seen = new HashSet<string>();
        foreach (var rotation in CubeRotations.All())
        {
            var centers = new char[CubeFaces.COUNT];
            for (var face = 0; face < CubeFaces.COUNT; face++)
            {
                centers[CubeFaces.FaceOf(rotation.Apply(CubeFaces.NORMALS[face]))] = scheme[face];
            }
            var matches = true;
            for (var face = 0; face < CubeFaces.COUNT; face++)
            {
                var given = stickers[face, 1, 1];
                if (given != CubeNet.MISSING && given != centers[face])
                {
                    matches = false;
                }
            }
            if (matches && seen.Add(new string(centers)))
            {
                yield return centers;
            }
        }
    }

    private static char[,,] Complete(char[] centers, char[,,] stickers)
    {
        var faceletAt = new Dictionary<(Vector3Int Position, int Face), Facelet>();
        for (var face = 0; face < CubeFaces.COUNT; face++)
        {
            for (var r = 0; r < 3; r++)
            {
                for (var c = 0; c < 3; c++)
                {
                    faceletAt[(CubeFaces.Position(face, r, c), face)] = new Facelet(face, r, c);
                }
            }
        }
        var cornerSlots = new List<Facelet[]>();
        var edgeSlots = new List<Facelet[]>();
        for (var x = -1; x <= 1; x++)
        {
            for (var y = -1; y <= 1; y++)
            {
                for (var z = -1; z <= 1; z++)
                {
                    var position = new Vector3Int(x, y, z);
                    var faces = new List<int>();
                    if (y != 0)
                    {
                        faces.Add(y > 0 ? CubeFaces.U : CubeFaces.D);
                    }
                    if (z != 0)
                    {
                        faces.Add(z > 0 ? CubeFaces.F : CubeFaces.B);
                    }
                    if (x != 0)
                    {
                        faces.Add(x > 0 ? CubeFaces.R : CubeFaces.L);
                    }
                    if (faces.Count == 3)
                    {
                        var normals = faces.Select(face => CubeFaces.NORMALS[face]).ToArray();
                        if (Vector3Int.Triple(normals[0], normals[1], normals[2]) > 0)
                        {
                            var swap = faces[1];
                            faces[1] = faces[2];
                            faces[2] = swap;
                        }
                        cornerSlots.Add(faces.Select(face => faceletAt[(position, face)]).ToArray());
                    }
                    else if (faces.Count == 2)
                    {
                        edgeSlots.Add(faces.Select(face => faceletAt[(position, face)]).ToArray());
                    }
                }
            }
        }
        var cornerSolutions = new CubiePlacementSolver(cornerSlots, centers, stickers).SolveByParity();
        var edgeSolutions = new CubiePlacementSolver(edgeSlots, centers, stickers).SolveByParity();
        for (var parity = 0; parity < 2; parity++)
        {
            if (cornerSolutions[parity] == null || edgeSolutions[parity] == null)
            {
                continue;
            }
            var result = (char[,,])stickers.Clone();
            for (var face = 0; face < CubeFaces.COUNT; face++)
            {
                result[face, 1, 1] = centers[face];
            }
            Fill(result, cornerSlots, cornerSolutions[parity]);
            Fill(result, edgeSlots, edgeSolutions[parity]);
            return result;
        }
        return null;
    }

    private static void Fill(char[,,] result, List<Facelet[]> slots, char[][] colors)
    {
        for (var s = 0; s < slots.Count; s++)
        {
            for (var i = 0; i < slots[s].Length; i++)
            {
                var facelet = slots[s][i];
                result[facelet.Face, facelet.R, facelet.C] = colors[s][i];
            }
        }
    }
}

public class CubiePlacementSolver
{
    private readonly int _count;
    private readonly int _size;
    private readonly char[][] _pieces;
    private readonly List<(int Piece, int Turn)>[] _candidates;
    private readonly int[] _order;
    private readonly int[] _chosenPiece;
    private readonly int[] _chosenTurn;
    private readonly bool[] _used;
    private readonly char[][][] _solutions = new char[2][][];

    public CubiePlacementSolver(List<Facelet[]> slots, char[] centers, char[,,] stickers)
    {
        _count = slots.Count;
        _size = slots[0].Length;
        _pieces = slots.Select(slot => slot.Select(f => centers[f.Face]).ToArray()).ToArray();
        _candidates = new List<(int Piece, int Turn)>[_count];
        for (var s = 0; s < _count; s++)
        {
            _candidates[s] = new List<(int Piece, int Turn)>();
            for (var p = 0; p < _count; p++)
            {
                for (var t = 0; t < _size; t++)
                {
                    var fits = true;
                    for (var i = 0; i < _size && fits; i++)
                    {
                        var facelet = slots[s][i];
                        var given = stickers[facelet.Face, facelet.R, facelet.C];
                        fits = given == CubeNet.MISSING || given == _pieces[p][(i + t) % _size];
                    }
                    if (fits)
                    {
                        _candidates[s].Add((p, t));
                    }
                }
            }
        }
        _order = Enumerable.Range(0, _count).OrderBy(s => _candidates[s].Count).ToArray();
        _chosenPiece = new int[_count];
        _chosenTurn = new int[_count];
        _used = new bool[_count];
    }

    public char[][][] SolveByParity()
    {
        Search(0, 0);
        return _solutions;
    }

    private void Search(int depth, int turnSum)
    {
        if (_solutions[0] != null && _solutions[1] != null)
        {
            return;
        }
        if (depth == _count)
        {
            Record(turnSum);
            return;
        }
        var slot = _order[depth];
        foreach (var (piece, turn) in _candidates[slot])
        {
            if (_used[piece])
            {
                continue;
            }
            _used[piece] = true;
            _chosenPiece[slot] = piece;
            _chosenTurn[slot] = turn;
            Search(depth + 1, turnSum + turn);
            _used[piece] = false;
        }
    }

    private void Record(int turnSum)
    {
        if (turnSum % _size != 0)
        {
            return;
        }
        var parity = PermutationParity.Of(_chosenPiece);
        if (_solutions[parity] != null)
        {
            return;
        }
        var colors = new char[_count][];
        for (var s = 0; s < _count; s++)
        {
            colors[s] = new char[_size];
            for (var i = 0; i < _size; i++)
            {
                colors[s][i] = _pieces[_chosenPiece[s]][(i + _chosenTurn[s]) % _size];
            }
        }
        _solutions[parity] = colors;
    }
}

public readonly record struct Vector3Int(int X, int Y, int Z)
{
    public static int Triple(Vector3Int a, Vector3Int b, Vector3Int c)
    {
        var crossX = a.Y * b.Z - a.Z * b.Y;
        var crossY = a.Z * b.X - a.X * b.Z;
        var crossZ = a.X * b.Y - a.Y * b.X;
        return crossX * c.X + crossY * c.Y + crossZ * c.Z;
    }
}

public readonly record struct Matrix3Int(int M00, int M01, int M02, int M10, int M11, int M12, int M20, int M21, int M22)
{
    public static readonly Matrix3Int IDENTITY = new(1, 0, 0, 0, 1, 0, 0, 0, 1);

    public Vector3Int Apply(Vector3Int v)
    {
        return new Vector3Int(M00 * v.X + M01 * v.Y + M02 * v.Z, M10 * v.X + M11 * v.Y + M12 * v.Z, M20 * v.X + M21 * v.Y + M22 * v.Z);
    }

    public static Matrix3Int operator *(Matrix3Int a, Matrix3Int b)
    {
        return new Matrix3Int(
            a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20,
            a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21,
            a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22,
            a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20,
            a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21,
            a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22,
            a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20,
            a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21,
            a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22);
    }
}

public static class CubeRotations
{
    private static readonly Matrix3Int TURN_X = new(1, 0, 0, 0, 0, -1, 0, 1, 0);
    private static readonly Matrix3Int TURN_Y = new(0, 0, 1, 0, 1, 0, -1, 0, 0);

    public static List<Matrix3Int> All()
    {
        var result = new List<Matrix3Int> { Matrix3Int.IDENTITY };
        var seen = new HashSet<Matrix3Int> { Matrix3Int.IDENTITY };
        for (var i = 0; i < result.Count; i++)
        {
            foreach (var turn in new[] { TURN_X, TURN_Y })
            {
                var next = turn * result[i];
                if (seen.Add(next))
                {
                    result.Add(next);
                }
            }
        }
        return result;
    }
}

public static class PermutationParity
{
    public static int Of(int[] permutation)
    {
        var visited = new bool[permutation.Length];
        var parity = 0;
        for (var i = 0; i < permutation.Length; i++)
        {
            if (visited[i])
            {
                continue;
            }
            var length = 0;
            var j = i;
            while (!visited[j])
            {
                visited[j] = true;
                j = permutation[j];
                length++;
            }
            parity ^= (length + 1) & 1;
        }
        return parity;
    }
}
