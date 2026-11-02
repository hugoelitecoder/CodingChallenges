using System;
using System.Collections.Generic;
using System.Linq;

class Player
{
    static void Main(string[] args)
    {
        var inputs = Console.ReadLine().Split(' ');
        var roomCount = int.Parse(inputs[0]);
        var batsCount = int.Parse(inputs[1]);
        var shaftsCount = int.Parse(inputs[2]);
        var agent = new CaveAgent(roomCount, batsCount, shaftsCount);
        while (true)
        {
            var line = Console.ReadLine();
            if (line == null)
            {
                break;
            }
            var room = int.Parse(line);
            var exits = Console.ReadLine().Split(' ').Select(int.Parse).ToArray();
            var clues = Console.ReadLine().Split(' ').Select(int.Parse).ToArray();
            agent.Observe(room, exits, clues[0] == 1, clues[1] == 1, clues[2] == 1);
            var action = agent.NextAction();
            if (agent.Guessed)
            {
                Console.Error.WriteLine("GUESS");
            }
            Console.WriteLine((action.Shoot ? "SHOOT " : "MOVE ") + action.Room);
        }
    }
}

readonly record struct CaveAction(bool Shoot, int Room);

readonly record struct CaveObservation(int Room, int Time, bool Bats, bool Shaft, bool Monster);

sealed class HazardSolver
{
    public const int EMPTY = 0;
    public const int BAT = 1;
    public const int SHAFT = 2;
    public const int MONSTER = 3;
    private const int NODE_BUDGET = 3000000;

    private readonly int[] _domain;
    private readonly int[][] _constraints;
    private readonly int[] _kinds;
    private readonly int[][] _varConstraints;
    private readonly int _batsLeft;
    private readonly int _shaftsLeft;
    private readonly int _unseen;
    private readonly int[] _assign;
    private int _bats;
    private int _shafts;
    private int _monsters;
    private bool _forbidMonster;
    private long _nodes;

    public int[] Possible { get; }
    public bool UnseenMonsterPossible { get; private set; }
    public bool Consistent { get; private set; }

    public HazardSolver(int[] domain, List<(int Kind, int[] Vars)> constraints, int batsLeft, int shaftsLeft, int unseen)
    {
        _domain = (int[])domain.Clone();
        _kinds = constraints.Select(c => c.Kind).ToArray();
        _constraints = constraints.Select(c => c.Vars).ToArray();
        var lists = new List<int>[domain.Length];
        for (var i = 0; i < lists.Length; i++)
        {
            lists[i] = new List<int>();
        }
        for (var c = 0; c < _constraints.Length; c++)
        {
            foreach (var v in _constraints[c])
            {
                lists[v].Add(c);
            }
        }
        _varConstraints = lists.Select(l => l.ToArray()).ToArray();
        _batsLeft = batsLeft;
        _shaftsLeft = shaftsLeft;
        _unseen = unseen;
        _assign = new int[domain.Length];
        Possible = new int[domain.Length];
    }

    public void Run()
    {
        Consistent = Search();
        if (!Consistent)
        {
            Array.Copy(_domain, Possible, _domain.Length);
            UnseenMonsterPossible = true;
            return;
        }
        for (var v = 0; v < _domain.Length; v++)
        {
            for (var t = 0; t < 4; t++)
            {
                var bit = 1 << t;
                if ((_domain[v] & bit) == 0 || (Possible[v] & bit) != 0)
                {
                    continue;
                }
                var saved = _domain[v];
                _domain[v] = bit;
                if (!Search() && _nodes > NODE_BUDGET)
                {
                    Possible[v] |= bit;
                }
                _domain[v] = saved;
            }
        }
        if (!UnseenMonsterPossible)
        {
            _forbidMonster = true;
            if (!Search() && _nodes > NODE_BUDGET)
            {
                UnseenMonsterPossible = true;
            }
            _forbidMonster = false;
        }
    }

    private bool Search()
    {
        _nodes = 0;
        _bats = 0;
        _shafts = 0;
        _monsters = 0;
        return Dfs(0);
    }

    private bool Dfs(int i)
    {
        if (++_nodes > NODE_BUDGET)
        {
            return false;
        }
        if (i == _domain.Length)
        {
            var bl = _batsLeft - _bats;
            var sl = _shaftsLeft - _shafts;
            var ml = 1 - _monsters;
            if (bl + sl + ml > _unseen)
            {
                return false;
            }
            for (var v = 0; v < _assign.Length; v++)
            {
                Possible[v] |= 1 << _assign[v];
            }
            if (ml == 1)
            {
                UnseenMonsterPossible = true;
            }
            return true;
        }
        for (var t = 0; t < 4; t++)
        {
            if ((_domain[i] & (1 << t)) == 0)
            {
                continue;
            }
            if (t == BAT && _bats >= _batsLeft)
            {
                continue;
            }
            if (t == SHAFT && _shafts >= _shaftsLeft)
            {
                continue;
            }
            if (t == MONSTER && (_monsters >= 1 || _forbidMonster))
            {
                continue;
            }
            _assign[i] = t;
            Count(t, 1);
            if (Feasible(i) && Dfs(i + 1))
            {
                Count(t, -1);
                return true;
            }
            Count(t, -1);
        }
        return false;
    }

    private void Count(int t, int delta)
    {
        if (t == BAT)
        {
            _bats += delta;
        }
        else if (t == SHAFT)
        {
            _shafts += delta;
        }
        else if (t == MONSTER)
        {
            _monsters += delta;
        }
    }

    private bool Feasible(int i)
    {
        foreach (var c in _varConstraints[i])
        {
            var kind = _kinds[c];
            var ok = false;
            foreach (var v in _constraints[c])
            {
                if (v <= i ? _assign[v] == kind : (_domain[v] & (1 << kind)) != 0)
                {
                    ok = true;
                    break;
                }
            }
            if (!ok)
            {
                return false;
            }
        }
        return true;
    }
}

sealed class CaveAgent
{
    private readonly int _roomCount;
    private readonly int _batsCount;
    private readonly int _shaftsCount;
    private readonly int[][] _exits;
    private readonly bool[] _seen;
    private readonly int[] _batRemovedAt;
    private readonly List<CaveObservation> _observations = new List<CaveObservation>();
    private int _time;
    private int _current;
    private int _lastMove = -1;

    public CaveAgent(int roomCount, int batsCount, int shaftsCount)
    {
        _roomCount = roomCount;
        _batsCount = batsCount;
        _shaftsCount = shaftsCount;
        _exits = new int[roomCount][];
        _seen = new bool[roomCount];
        _batRemovedAt = Enumerable.Repeat(-1, roomCount).ToArray();
    }

    public void Observe(int room, int[] exits, bool bats, bool shaft, bool monster)
    {
        if (_lastMove >= 0 && room != _lastMove)
        {
            _batRemovedAt[_lastMove] = _time;
        }
        _exits[room] = exits;
        _seen[room] = true;
        foreach (var e in exits)
        {
            _seen[e] = true;
        }
        _observations.Add(new CaveObservation(room, _time, bats, shaft, monster));
        _current = room;
        _time++;
    }

    public bool Guessed { get; private set; }

    public CaveAction NextAction()
    {
        Guessed = false;
        var vars = new List<int>();
        var index = Enumerable.Repeat(-1, _roomCount).ToArray();
        for (var r = 0; r < _roomCount; r++)
        {
            if (_seen[r] && _exits[r] == null && _batRemovedAt[r] < 0)
            {
                index[r] = vars.Count;
                vars.Add(r);
            }
        }
        var domain = Enumerable.Repeat(15, vars.Count).ToArray();
        var constraints = new List<(int Kind, int[] Vars)>();
        foreach (var o in _observations)
        {
            var near = _exits[o.Room].Where(e => index[e] >= 0).Select(e => index[e]).ToArray();
            var batFixed = _exits[o.Room].Any(e => _batRemovedAt[e] > o.Time);
            AddClue(domain, constraints, near, HazardSolver.BAT, o.Bats, batFixed);
            AddClue(domain, constraints, near, HazardSolver.SHAFT, o.Shaft, false);
            AddClue(domain, constraints, near, HazardSolver.MONSTER, o.Monster, false);
        }
        var unseen = _seen.Count(s => !s);
        var batsLeft = _batsCount - _batRemovedAt.Count(t => t >= 0);
        var solver = new HazardSolver(domain, constraints, batsLeft, _shaftsCount, unseen);
        solver.Run();
        var possible = solver.Possible;

        var monsterRooms = vars.Where(r => (possible[index[r]] & (1 << HazardSolver.MONSTER)) != 0).ToList();
        if (!solver.UnseenMonsterPossible && monsterRooms.Count == 1)
        {
            var target = monsterRooms[0];
            if (_exits[_current].Contains(target))
            {
                return new CaveAction(true, target);
            }
            var step = StepToward(r => r == target);
            if (step >= 0)
            {
                return Move(step);
            }
        }

        var safeMask = 1 << HazardSolver.EMPTY;
        var safe = StepToward(r => _exits[r] == null && (_batRemovedAt[r] >= 0 || (index[r] >= 0 && possible[index[r]] == safeMask)));
        if (safe >= 0)
        {
            return Move(safe);
        }
        var batMask = safeMask | (1 << HazardSolver.BAT);
        var bat = StepToward(r => index[r] >= 0 && (possible[index[r]] & ~batMask) == 0);
        if (bat >= 0)
        {
            return Move(bat);
        }
        Guessed = true;
        var bestRisk = int.MaxValue;
        var best = -1;
        foreach (var r in vars)
        {
            var risk = 0;
            for (var t = 1; t < 4; t++)
            {
                if ((possible[index[r]] & (1 << t)) != 0)
                {
                    risk += t == HazardSolver.BAT ? 1 : 3;
                }
            }
            if (risk < bestRisk && StepToward(x => x == r) >= 0)
            {
                bestRisk = risk;
                best = r;
            }
        }
        var guess = best >= 0 ? StepToward(x => x == best) : _exits[_current][0];
        return Move(guess);
    }

    private CaveAction Move(int room)
    {
        _lastMove = room;
        return new CaveAction(false, room);
    }

    private static void AddClue(int[] domain, List<(int Kind, int[] Vars)> constraints, int[] near, int kind, bool clue, bool satisfied)
    {
        if (!clue)
        {
            foreach (var v in near)
            {
                domain[v] &= ~(1 << kind);
            }
        }
        else if (!satisfied && near.Length > 0)
        {
            constraints.Add((kind, near));
        }
    }

    private int StepToward(Func<int, bool> isTarget)
    {
        var parent = Enumerable.Repeat(-2, _roomCount).ToArray();
        var queue = new Queue<int>();
        parent[_current] = -1;
        queue.Enqueue(_current);
        while (queue.Count > 0)
        {
            var u = queue.Dequeue();
            foreach (var e in _exits[u])
            {
                if (parent[e] != -2)
                {
                    continue;
                }
                if (_exits[e] != null)
                {
                    parent[e] = u;
                    queue.Enqueue(e);
                }
                else if (isTarget(e))
                {
                    parent[e] = u;
                    var node = e;
                    while (parent[node] != _current)
                    {
                        node = parent[node];
                    }
                    return node;
                }
            }
        }
        return -1;
    }
}
