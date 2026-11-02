using System;
using System.Collections.Generic;
using System.Diagnostics;
class Player
{
    const int MaxFlames = 64;
    const int MaxGlyphs = 8;
    const int BeamWidth = 420;
    const int MaxDepth = 9;
    const int TimeLimitMs = 82;
    static int Height;
    static int Width;
    static int Cells;
    static bool[] Wall;
    static int[] Occ;
    static int OccStamp;
    static int[] CellX;
    static int[] CellY;
    static short[] ActionDest;
    static short[] AttractNext;
    static short[] AttractO1;
    static short[] AttractO2;
    static int[] AttractOrder;
    static ulong[] FlameRand;
    static ulong[] GlyphRand;
    static ulong[] PosRand;
    static readonly string[] ActionNames = { "PASS", "MOVE N", "MOVE S", "MOVE E", "MOVE W", "JUMP N", "JUMP S", "JUMP E", "JUMP W", "IMMO NE", "IMMO NW", "IMMO SE", "IMMO SW" };
    static readonly int[] MoveDx = { 0, 0, 0, 1, -1, 0, 0, 2, -2, 1, -1, 1, -1 };
    static readonly int[] MoveDy = { 0, -1, 1, 0, 0, -2, 2, 0, 0, -1, -1, 1, 1 };
    static readonly int[] ActionOrder = { 5, 6, 7, 8, 1, 2, 3, 4, 9, 10, 11, 12, 0 };
    static readonly List<Node> Cur = new List<Node>(BeamWidth + 16);
    static readonly List<Node> Nxt = new List<Node>(BeamWidth * 8);
    static readonly Dictionary<ulong, int> Seen = new Dictionary<ulong, int>(BeamWidth * 16);
    static readonly Stack<Node> Pool = new Stack<Node>(BeamWidth * 64);
    static void Main(string[] args)
    {
        var first = Console.ReadLine();
        if (first == null) return;
        Parse2(first, out Height, out Width);
        Cells = Height * Width;
        Wall = new bool[Cells];
        Occ = new int[Cells];
        CellX = new int[Cells];
        CellY = new int[Cells];
        for (var y = 0; y < Height; y++)
        {
            var row = Console.ReadLine();
            for (var x = 0; x < Width; x++)
            {
                var c = Cell(x, y);
                Wall[c] = row[x] == '#';
                CellX[c] = x;
                CellY[c] = y;
            }
        }
        Precompute();
        while (true)
        {
            var line = Console.ReadLine();
            if (line == null) break;
            if (line.Length == 0) continue;
            var root = Rent();
            root.Clear();
            Parse2(line, out var px, out var py);
            root.Pos = Cell(px, py);
            var hap = Console.ReadLine();
            Parse3(hap, out root.Hp, out root.Ap, out root.Jumps);
            root.FirstAction = -1;
            var flameCount = int.Parse(Console.ReadLine());
            root.FlameCount = flameCount;
            for (var i = 0; i < flameCount; i++)
            {
                var p = Console.ReadLine();
                Parse2(p, out var x, out var y);
                root.Flames[i] = Cell(x, y);
            }
            var glyphCount = int.Parse(Console.ReadLine());
            root.GlyphCount = glyphCount;
            for (var i = 0; i < glyphCount; i++)
            {
                var p = Console.ReadLine();
                Parse2(p, out var x, out var y);
                root.Glyphs[i] = Cell(x, y);
            }
            var validMask = 0;
            var validActionCount = int.Parse(Console.ReadLine());
            for (var i = 0; i < validActionCount; i++)
            {
                var code = ActionCode(Console.ReadLine());
                if (code >= 0) validMask |= 1 << code;
            }
            Console.WriteLine(Search(root, validMask));
        }
    }
    static string Search(Node root, int rootValidMask)
    {
        if (root.FlameCount == 0 && root.GlyphCount == 0)
        {
            Return(root);
            return (rootValidMask & 1) != 0 ? "PASS" : FirstValid(rootValidMask);
        }
        var sw = Stopwatch.StartNew();
        Cur.Clear();
        Nxt.Clear();
        Cur.Add(root);
        var bestScore = int.MinValue;
        var bestAction = -1;
        for (var depth = 0; depth < MaxDepth; depth++)
        {
            if (sw.ElapsedMilliseconds >= TimeLimitMs) break;
            Nxt.Clear();
            Seen.Clear();
            for (var i = 0; i < Cur.Count; i++)
            {
                var node = Cur[i];
                if (node.Dead || node.Passed) continue;
                for (var ai = 0; ai < ActionOrder.Length; ai++)
                {
                    var action = ActionOrder[ai];
                    if (depth == 0 && (rootValidMask & (1 << action)) == 0) continue;
                    if (!CanApply(node, action)) continue;
                    if (!WorthTrying(node, action)) continue;
                    var child = Rent(node);
                    child.Depth = node.Depth + 1;
                    child.FirstAction = node.FirstAction < 0 ? action : node.FirstAction;
                    if (!Apply(child, action))
                    {
                        Return(child);
                        continue;
                    }
                    var score = Evaluate(child);
                    child.Score = score;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestAction = child.FirstAction;
                    }
                    if (child.Passed || child.Ap == 0 || child.Depth >= MaxDepth || child.FlameCount + child.GlyphCount == 0)
                    {
                        Return(child);
                        continue;
                    }
                    child.Hash = ComputeHash(child);
                    if (Seen.TryGetValue(child.Hash, out var oldScore) && oldScore >= score)
                    {
                        Return(child);
                        continue;
                    }
                    Seen[child.Hash] = score;
                    Nxt.Add(child);
                }
            }
            if (Nxt.Count == 0) break;
            Nxt.Sort((a, b) => b.Score.CompareTo(a.Score));
            if (Nxt.Count > BeamWidth)
            {
                for (var i = BeamWidth; i < Nxt.Count; i++) Return(Nxt[i]);
                Nxt.RemoveRange(BeamWidth, Nxt.Count - BeamWidth);
            }
            for (var i = 0; i < Cur.Count; i++) Return(Cur[i]);
            Cur.Clear();
            Cur.AddRange(Nxt);
            Nxt.Clear();
        }
        for (var i = 0; i < Cur.Count; i++) Return(Cur[i]);
        Cur.Clear();
        Nxt.Clear();
        if (bestAction >= 0 && (rootValidMask & (1 << bestAction)) != 0) return ActionNames[bestAction];
        return GreedyFallback(root, rootValidMask);
    }
    static bool WorthTrying(Node n, int action)
    {
        if (action == 0) return n.Ap <= 2 || n.Depth >= 2 || n.FlameCount == 0;
        if (action >= 9)
        {
            if (n.Hp <= 12 || n.FlameCount == 0) return false;
            var nearest = NearestTargetDistance(n, n.Pos);
            return nearest <= 4 || n.FlameCount >= 4;
        }
        if (n.Depth < 3) return true;
        var dest = ActionDest[action * Cells + n.Pos];
        if (dest < 0) return false;
        if (HasTargetAt(n, dest)) return true;
        var oldDistance = NearestTargetDistance(n, n.Pos);
        var newDistance = NearestTargetDistance(n, dest);
        return newDistance <= oldDistance + 1;
    }
    static string GreedyFallback(Node root, int validMask)
    {
        var best = -1;
        var bestScore = int.MinValue;
        for (var ai = 0; ai < ActionOrder.Length; ai++)
        {
            var action = ActionOrder[ai];
            if ((validMask & (1 << action)) == 0 || action == 0) continue;
            var dest = ActionDest[action * Cells + root.Pos];
            if (dest < 0) continue;
            var score = -NearestTargetDistance(root, dest) * 1000;
            if (action >= 5 && action <= 8) score += 300;
            if (HasTargetAt(root, dest)) score += 5000;
            if (score > bestScore)
            {
                bestScore = score;
                best = action;
            }
        }
        if (best >= 0) return ActionNames[best];
        return FirstValid(validMask);
    }
    static bool CanApply(Node n, int action)
    {
        if (action == 0) return true;
        if (ActionDest[action * Cells + n.Pos] < 0) return false;
        if (action <= 4) return n.Ap >= 1 && n.Hp > 1;
        if (action <= 8) return n.Ap >= 2 && n.Jumps > 0 && n.Hp > 1;
        return n.Ap >= 1 && n.Hp > 5;
    }
    static bool Apply(Node n, int action)
    {
        if (action == 0) return ApplyPass(n);
        var dest = ActionDest[action * Cells + n.Pos];
        if (action <= 4) return ApplyMove(n, dest, false);
        if (action <= 8) return ApplyMove(n, dest, true);
        return ApplyImmo(n, dest);
    }
    static bool ApplyPass(Node n)
    {
        n.Passed = true;
        n.Ap = 10;
        n.Jumps = 2;
        Mark(n);
        var charCell = n.Pos;
        for (var i = 0; i < n.GlyphCount; i++)
        {
            var g = n.Glyphs[i];
            if (g == charCell || Occ[g] == OccStamp || n.FlameCount >= MaxFlames) continue;
            n.Flames[n.FlameCount++] = g;
            Occ[g] = OccStamp;
        }
        n.GlyphCount = 0;
        return true;
    }
    static bool ApplyMove(Node n, int destination, bool jump)
    {
        n.Pos = destination;
        if (jump)
        {
            n.Ap -= 2;
            n.Jumps--;
        }
        else n.Ap--;
        n.Hp--;
        if (n.Hp <= 0)
        {
            n.Dead = true;
            return false;
        }
        Mark(n);
        if (Occ[destination] == OccStamp)
        {
            RemoveFlame(n, destination);
            Occ[destination] = 0;
            n.Hp++;
            if (!PushAdjacent(n, destination))
            {
                n.Dead = true;
                return false;
            }
        }
        if (!Attract(n, destination, true))
        {
            n.Dead = true;
            return false;
        }
        return true;
    }
    static bool ApplyImmo(Node n, int target)
    {
        n.Ap--;
        n.Hp -= 5;
        if (n.Hp <= 0)
        {
            n.Dead = true;
            return false;
        }
        Mark(n);
        return Attract(n, target, false);
    }
    static bool PushAdjacent(Node n, int charCell)
    {
        var cx = CellX[charCell];
        var cy = CellY[charCell];
        Span<int> indexes = stackalloc int[8];
        Span<int> targets = stackalloc int[8];
        var count = 0;
        for (var i = 0; i < n.FlameCount; i++)
        {
            var f = n.Flames[i];
            var fx = CellX[f];
            var fy = CellY[f];
            var dx = Sign(fx - cx);
            var dy = Sign(fy - cy);
            if (dx == 0 && dy == 0) continue;
            if (Abs(fx - cx) > 1 || Abs(fy - cy) > 1) continue;
            var tx = fx + dx;
            var ty = fy + dy;
            if (!InBounds(tx, ty)) return false;
            var target = Cell(tx, ty);
            if (Wall[target] || Occ[target] == OccStamp) return false;
            if (dx != 0 && dy != 0)
            {
                var o1 = Cell(fx + dx, fy);
                var o2 = Cell(fx, fy + dy);
                if (Wall[o1] || Wall[o2] || Occ[o1] == OccStamp || Occ[o2] == OccStamp) return false;
            }
            indexes[count] = i;
            targets[count] = target;
            count++;
        }
        for (var i = 0; i < count; i++) Occ[n.Flames[indexes[i]]] = 0;
        for (var i = 0; i < count; i++)
        {
            n.Flames[indexes[i]] = targets[i];
            Occ[targets[i]] = OccStamp;
        }
        return true;
    }
    static bool Attract(Node n, int target, bool dieOnCharacter)
    {
        Span<int> order = stackalloc int[MaxFlames];
        Span<int> keys = stackalloc int[MaxFlames];
        for (var i = 0; i < n.FlameCount; i++)
        {
            order[i] = i;
            keys[i] = AttractOrder[n.Flames[i] * Cells + target];
        }
        for (var i = 1; i < n.FlameCount; i++)
        {
            var oi = order[i];
            var ki = keys[i];
            var j = i - 1;
            while (j >= 0 && keys[j] > ki)
            {
                order[j + 1] = order[j];
                keys[j + 1] = keys[j];
                j--;
            }
            order[j + 1] = oi;
            keys[j + 1] = ki;
        }
        var charCell = n.Pos;
        for (var k = 0; k < n.FlameCount; k++)
        {
            var index = order[k];
            var old = n.Flames[index];
            var pair = old * Cells + target;
            var next = AttractNext[pair];
            if (next < 0) continue;
            Occ[old] = 0;
            if (next == charCell)
            {
                Occ[old] = OccStamp;
                if (dieOnCharacter) return false;
                continue;
            }
            var blocked = Wall[next] || Occ[next] == OccStamp;
            var o1 = AttractO1[pair];
            if (!blocked && o1 >= 0)
            {
                var o2 = AttractO2[pair];
                blocked = Wall[o1] || Wall[o2] || Occ[o1] == OccStamp || Occ[o2] == OccStamp || (!dieOnCharacter && (o1 == charCell || o2 == charCell));
            }
            if (blocked)
            {
                Occ[old] = OccStamp;
                continue;
            }
            n.Flames[index] = next;
            Occ[next] = OccStamp;
        }
        return true;
    }
    static void Mark(Node n)
    {
        OccStamp++;
        if (OccStamp == int.MaxValue)
        {
            Array.Clear(Occ, 0, Occ.Length);
            OccStamp = 1;
        }
        for (var i = 0; i < n.FlameCount; i++) Occ[n.Flames[i]] = OccStamp;
    }
    static bool RemoveFlame(Node n, int cell)
    {
        for (var i = 0; i < n.FlameCount; i++)
        {
            if (n.Flames[i] != cell) continue;
            n.FlameCount--;
            n.Flames[i] = n.Flames[n.FlameCount];
            return true;
        }
        return false;
    }
    static int Evaluate(Node n)
    {
        if (n.Dead) return int.MinValue / 4;
        if (n.FlameCount == 0 && n.GlyphCount == 0) return 1000000000 + n.Hp * 1000000 + n.Ap * 300 + n.Jumps * 1500 - n.Depth * 80;
        var nearestFlame = 99;
        var nearestGlyph = 99;
        var danger = 0;
        var estimatedCost = 0;
        var onGlyph = 0;
        var px = CellX[n.Pos];
        var py = CellY[n.Pos];
        for (var i = 0; i < n.FlameCount; i++)
        {
            var f = n.Flames[i];
            var d = Abs(px - CellX[f]) + Abs(py - CellY[f]);
            if (d < nearestFlame) nearestFlame = d;
            if (Max(Abs(px - CellX[f]), Abs(py - CellY[f])) == 1) danger++;
            estimatedCost += Max(0, ((d + 1) >> 1) - 1);
        }
        for (var i = 0; i < n.GlyphCount; i++)
        {
            var g = n.Glyphs[i];
            var d = Abs(px - CellX[g]) + Abs(py - CellY[g]);
            if (d < nearestGlyph) nearestGlyph = d;
            if (g == n.Pos) onGlyph = 1;
            estimatedCost += (d + 1) >> 1;
        }
        var nearest = nearestFlame < nearestGlyph ? nearestFlame : nearestGlyph;
        var score = 0;
        score += n.Hp * 1000000;
        score -= estimatedCost * 65000;
        score -= n.FlameCount * 57000;
        score -= n.GlyphCount * 32000;
        score -= nearest * 7500;
        score -= danger * 32000;
        score += onGlyph * 52000;
        score += n.Jumps * 3600;
        score += n.Ap * 450;
        score -= n.Depth * 180;
        if (n.Passed) score -= n.FlameCount == 0 ? 0 : 100000;
        return score;
    }
    static int NearestTargetDistance(Node n, int pos)
    {
        var best = 99;
        var px = CellX[pos];
        var py = CellY[pos];
        for (var i = 0; i < n.FlameCount; i++)
        {
            var f = n.Flames[i];
            var d = Abs(px - CellX[f]) + Abs(py - CellY[f]);
            if (d < best) best = d;
        }
        for (var i = 0; i < n.GlyphCount; i++)
        {
            var g = n.Glyphs[i];
            var d = Abs(px - CellX[g]) + Abs(py - CellY[g]);
            if (d < best) best = d;
        }
        return best;
    }
    static bool HasTargetAt(Node n, int pos)
    {
        for (var i = 0; i < n.FlameCount; i++) if (n.Flames[i] == pos) return true;
        for (var i = 0; i < n.GlyphCount; i++) if (n.Glyphs[i] == pos) return true;
        return false;
    }
    static ulong ComputeHash(Node n)
    {
        unchecked
        {
            var h = 1469598103934665603UL ^ PosRand[n.Pos];
            h ^= (ulong)n.Ap * 1099511628211UL;
            h ^= (ulong)n.Jumps * 14029467366897019727UL;
            h ^= (ulong)n.FlameCount * 1609587929392839161UL;
            h ^= (ulong)n.GlyphCount * 9650029242287828579UL;
            for (var i = 0; i < n.FlameCount; i++) h += FlameRand[n.Flames[i]];
            for (var i = 0; i < n.GlyphCount; i++) h += GlyphRand[n.Glyphs[i]];
            return h;
        }
    }
    static void Precompute()
    {
        ActionDest = new short[13 * Cells];
        AttractNext = new short[Cells * Cells];
        AttractO1 = new short[Cells * Cells];
        AttractO2 = new short[Cells * Cells];
        AttractOrder = new int[Cells * Cells];
        FlameRand = new ulong[Cells];
        GlyphRand = new ulong[Cells];
        PosRand = new ulong[Cells];
        for (var i = 0; i < ActionDest.Length; i++) ActionDest[i] = -1;
        for (var i = 0; i < AttractNext.Length; i++)
        {
            AttractNext[i] = -1;
            AttractO1[i] = -1;
            AttractO2[i] = -1;
        }
        var seed = 88172645463393265UL;
        for (var i = 0; i < Cells; i++)
        {
            FlameRand[i] = NextRand(ref seed);
            GlyphRand[i] = NextRand(ref seed);
            PosRand[i] = NextRand(ref seed);
        }
        PrecomputeActions();
        PrecomputeAttraction();
    }
    static void PrecomputeActions()
    {
        for (var c = 0; c < Cells; c++)
        {
            var x = CellX[c];
            var y = CellY[c];
            for (var a = 1; a < ActionNames.Length; a++)
            {
                var nx = x + MoveDx[a];
                var ny = y + MoveDy[a];
                if (!InBounds(nx, ny)) continue;
                var d = Cell(nx, ny);
                if (Wall[d]) continue;
                ActionDest[a * Cells + c] = (short)d;
            }
        }
    }
    static void PrecomputeAttraction()
    {
        var angle = new int[Width * 2 - 1, Height * 2 - 1];
        for (var dx = -(Width - 1); dx <= Width - 1; dx++)
        {
            for (var dy = -(Height - 1); dy <= Height - 1; dy++)
            {
                if (dx == 0 && dy == 0)
                {
                    angle[dx + Width - 1, dy + Height - 1] = 0;
                    continue;
                }
                var a = Math.Atan2(dx, -dy);
                if (a < 0) a += Math.PI * 2.0;
                angle[dx + Width - 1, dy + Height - 1] = (int)(a * 100000.0);
            }
        }
        for (var from = 0; from < Cells; from++)
        {
            var fx = CellX[from];
            var fy = CellY[from];
            for (var target = 0; target < Cells; target++)
            {
                var tx = CellX[target];
                var ty = CellY[target];
                var pair = from * Cells + target;
                var dxOrder = fx - tx;
                var dyOrder = fy - ty;
                AttractOrder[pair] = (Abs(dxOrder) + Abs(dyOrder)) * 1000000 + angle[dxOrder + Width - 1, dyOrder + Height - 1];
                var vx = tx - fx;
                var vy = ty - fy;
                if (vx == 0 && vy == 0) continue;
                var sx = 0;
                var sy = 0;
                var ax = Abs(vx);
                var ay = Abs(vy);
                if (vx == 0) sy = Sign(vy);
                else if (vy == 0) sx = Sign(vx);
                else if (ax == ay)
                {
                    sx = Sign(vx);
                    sy = Sign(vy);
                }
                else if (ax > ay) sx = Sign(vx);
                else sy = Sign(vy);
                var next = Cell(fx + sx, fy + sy);
                AttractNext[pair] = (short)next;
                if (sx != 0 && sy != 0)
                {
                    AttractO1[pair] = (short)Cell(fx + sx, fy);
                    AttractO2[pair] = (short)Cell(fx, fy + sy);
                }
            }
        }
    }
    static Node Rent()
    {
        return Pool.Count == 0 ? new Node() : Pool.Pop();
    }
    static Node Rent(Node other)
    {
        var n = Rent();
        n.Pos = other.Pos;
        n.Hp = other.Hp;
        n.Ap = other.Ap;
        n.Jumps = other.Jumps;
        n.FlameCount = other.FlameCount;
        n.GlyphCount = other.GlyphCount;
        n.Depth = other.Depth;
        n.Score = other.Score;
        n.FirstAction = other.FirstAction;
        n.Dead = other.Dead;
        n.Passed = other.Passed;
        n.Hash = other.Hash;
        Array.Copy(other.Flames, n.Flames, other.FlameCount);
        Array.Copy(other.Glyphs, n.Glyphs, other.GlyphCount);
        return n;
    }
    static void Return(Node n)
    {
        if (Pool.Count < BeamWidth * 96) Pool.Push(n);
    }
    static int ActionCode(string action)
    {
        if (action.Length == 4) return 0;
        if (action[0] == 'M')
        {
            var c = action[5];
            if (c == 'N') return 1;
            if (c == 'S') return 2;
            if (c == 'E') return 3;
            return 4;
        }
        if (action[0] == 'J')
        {
            var c = action[5];
            if (c == 'N') return 5;
            if (c == 'S') return 6;
            if (c == 'E') return 7;
            return 8;
        }
        var c1 = action[5];
        var c2 = action[6];
        if (c1 == 'N') return c2 == 'E' ? 9 : 10;
        return c2 == 'E' ? 11 : 12;
    }
    static string FirstValid(int validMask)
    {
        for (var i = 0; i < ActionNames.Length; i++) if ((validMask & (1 << i)) != 0) return ActionNames[i];
        return "PASS";
    }
    static void Parse2(string s, out int a, out int b)
    {
        var i = 0;
        a = ReadInt(s, ref i);
        b = ReadInt(s, ref i);
    }
    static void Parse3(string s, out int a, out int b, out int c)
    {
        var i = 0;
        a = ReadInt(s, ref i);
        b = ReadInt(s, ref i);
        c = ReadInt(s, ref i);
    }
    static int ReadInt(string s, ref int i)
    {
        while (i < s.Length && s[i] == ' ') i++;
        var v = 0;
        while (i < s.Length && s[i] != ' ')
        {
            v = v * 10 + s[i] - '0';
            i++;
        }
        return v;
    }
    static ulong NextRand(ref ulong x)
    {
        x ^= x << 7;
        x ^= x >> 9;
        return x * 1181783497276652981UL;
    }
    static bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;
    static int Cell(int x, int y) => y * Width + x;
    static int Sign(int v) => v > 0 ? 1 : v < 0 ? -1 : 0;
    static int Abs(int v) => v < 0 ? -v : v;
    static int Max(int a, int b) => a > b ? a : b;
    class Node
    {
        public int Pos;
        public int Hp;
        public int Ap;
        public int Jumps;
        public int FlameCount;
        public int GlyphCount;
        public int Depth;
        public int Score;
        public int FirstAction;
        public bool Dead;
        public bool Passed;
        public ulong Hash;
        public readonly int[] Flames = new int[MaxFlames];
        public readonly int[] Glyphs = new int[MaxGlyphs];
        public void Clear()
        {
            Pos = 0;
            Hp = 0;
            Ap = 0;
            Jumps = 0;
            FlameCount = 0;
            GlyphCount = 0;
            Depth = 0;
            Score = 0;
            FirstAction = -1;
            Dead = false;
            Passed = false;
            Hash = 0;
        }
    }
}