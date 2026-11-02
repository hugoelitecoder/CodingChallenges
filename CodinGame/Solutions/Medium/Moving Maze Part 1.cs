using System;
using System.Collections.Generic;

class Solution
{
    static void Main(string[] args)
    {
        var rows = new string[MovingMazeSolver.SIZE];
        for (var i = 0; i < rows.Length; i++)
        {
            rows[i] = Console.ReadLine();
        }
        var extra = Console.ReadLine();
        var tile = string.IsNullOrEmpty(extra) ? '\0' : extra.Trim()[0];
        foreach (var line in MovingMazeSolver.Solve(rows, tile))
        {
            Console.WriteLine(line);
        }
    }
}

static class MovingMazeSolver
{
    public const int SIZE = 7;

    private static readonly int[] DR = { -1, 1, 0, 0 };
    private static readonly int[] DC = { 0, 0, -1, 1 };

    private const int UP = 0;
    private const int DOWN = 1;
    private const int LEFT = 2;
    private const int RIGHT = 3;

    public static string[] Solve(string[] rows, char extra)
    {
        var grid = new char[SIZE, SIZE];
        for (var r = 0; r < SIZE; r++)
        {
            for (var c = 0; c < SIZE; c++)
            {
                grid[r, c] = rows[r][c];
            }
        }
        var result = TryPath(grid);
        if (result != null || extra == '\0')
        {
            return result;
        }
        for (var line = 1; line < SIZE; line += 2)
        {
            for (var dir = 0; dir < 4; dir++)
            {
                result = TryPath(Shift(grid, line, dir, extra));
                if (result != null)
                {
                    return result;
                }
            }
        }
        return null;
    }

    private static char[,] Shift(char[,] grid, int line, int dir, char extra)
    {
        var next = (char[,])grid.Clone();
        for (var k = 0; k < SIZE; k++)
        {
            switch (dir)
            {
                case RIGHT:
                    next[line, k] = k == 0 ? extra : grid[line, k - 1];
                    break;
                case LEFT:
                    next[line, k] = k == SIZE - 1 ? extra : grid[line, k + 1];
                    break;
                case DOWN:
                    next[k, line] = k == 0 ? extra : grid[k - 1, line];
                    break;
                default:
                    next[k, line] = k == SIZE - 1 ? extra : grid[k + 1, line];
                    break;
            }
        }
        return next;
    }

    private static string[] TryPath(char[,] grid)
    {
        var start = -1;
        for (var i = 0; i < SIZE * SIZE; i++)
        {
            if (grid[i / SIZE, i % SIZE] == 'P')
            {
                start = i;
            }
        }
        if (start < 0)
        {
            return null;
        }
        var prev = new int[SIZE * SIZE];
        Array.Fill(prev, -2);
        prev[start] = -1;
        var queue = new Queue<int>();
        queue.Enqueue(start);
        var goal = -1;
        while (queue.Count > 0 && goal < 0)
        {
            var cur = queue.Dequeue();
            var r = cur / SIZE;
            var c = cur % SIZE;
            for (var d = 0; d < 4; d++)
            {
                if (!CanExit(grid[r, c], d))
                {
                    continue;
                }
                var nr = r + DR[d];
                var nc = c + DC[d];
                if (nr < 0 || nr >= SIZE || nc < 0 || nc >= SIZE)
                {
                    continue;
                }
                var nxt = nr * SIZE + nc;
                if (prev[nxt] != -2 || !CanEnter(grid[nr, nc], d))
                {
                    continue;
                }
                prev[nxt] = cur;
                if (grid[nr, nc] == 'T')
                {
                    goal = nxt;
                    break;
                }
                queue.Enqueue(nxt);
            }
        }
        if (goal < 0)
        {
            return null;
        }
        var onPath = new bool[SIZE * SIZE];
        for (var at = goal; at >= 0; at = prev[at])
        {
            onPath[at] = true;
        }
        var lines = new string[SIZE];
        for (var r = 0; r < SIZE; r++)
        {
            var row = new char[SIZE];
            for (var c = 0; c < SIZE; c++)
            {
                row[c] = onPath[r * SIZE + c] ? grid[r, c] : '#';
            }
            lines[r] = new string(row);
        }
        return lines;
    }

    private static bool CanExit(char tile, int dir)
    {
        switch (tile)
        {
            case '+':
            case 'P':
                return true;
            case '|':
                return dir == UP || dir == DOWN;
            case '-':
                return dir == LEFT || dir == RIGHT;
            case '<':
                return dir == LEFT;
            case '>':
                return dir == RIGHT;
            case '^':
                return dir == UP;
            case 'v':
                return dir == DOWN;
            default:
                return false;
        }
    }

    private static bool CanEnter(char tile, int move)
    {
        switch (tile)
        {
            case '+':
            case 'T':
                return true;
            case '|':
                return move == UP || move == DOWN;
            case '-':
                return move == LEFT || move == RIGHT;
            case '<':
                return move != RIGHT;
            case '>':
                return move != LEFT;
            case '^':
                return move != DOWN;
            case 'v':
                return move != UP;
            default:
                return false;
        }
    }
}
