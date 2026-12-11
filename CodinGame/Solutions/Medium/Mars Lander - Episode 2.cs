using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;

public class Player
{
    private const double G = 3.711;
    private static int _left, _right, _pad, _padSegment;
    private static bool _folded, _fastStart;
    private static Vector2[] _terrain = Array.Empty<Vector2>();
    private static readonly List<Vector2> _path = new();
    private static readonly Dictionary<(Vector2, Vector2, int, int), (float, Vector2[])> _routes = new();
    private static int _waypoint, _turn, _lastPlan;
    private static float _clearance;
    private static int _previousRate;
    private readonly record struct Policy(int ClimbTilt, int Margin, int Descent, double Coast, float Goal, int Transit = 25, int Cruise = 0, int Route = 0, int Look = 3, float Entry = 0, bool Blend = false, int ExitSpeed = 0, int Response = 7, int Step = 8, double Smooth = 0.008, bool FullTurn = false);
    private static Policy _policy = new(50, 150, 34, 0, 0.5f, Smooth: 0);
    private const int MaxTurn = 15;
    private const int RecoveryAfter = 48;
    public static void Main()
    {
        var n = int.Parse(Console.ReadLine()!);
        var x = new int[n];
        var y = new int[n];
        for (var i = 0; i < n; i++)
        {
            var p = Array.ConvertAll(Console.ReadLine()!.Split(' '), int.Parse);
            x[i] = p[0];
            y[i] = p[1];
        }
        Console.Error.WriteLine(string.Join(",", x));
        Console.Error.WriteLine(string.Join(",", y));
        Init(x, y);
        var first = true;
        while (Console.ReadLine() is string line)
        {
            if (first) Console.Error.WriteLine(line);
            var p = Array.ConvertAll(line.Split(' '), int.Parse);
            if (first) ChoosePolicy(p[0], p[1], p[2], p[3], p[4], p[5], p[6]);
            first = false;
            var (angle, power) = Control(p[0], p[1], p[2], p[3], p[5], p[6]);
            Console.WriteLine($"{angle} {power}");
        }
    }

    internal static void Init(int[] x, int[] y)
    {
        _terrain = new Vector2[x.Length];
        ResetPath();
        _routes.Clear();
        _folded = false;
        for (var i = 0; i < x.Length; i++)
        {
            _terrain[i] = new Vector2(x[i], y[i]);
            if (i > 0 && x[i] <= x[i - 1]) _folded = true;
        }
        for (var i = 1; i < x.Length; i++)
        {
            if (y[i] != y[i - 1] || x[i] <= x[i - 1]) continue;
            _left = x[i - 1];
            _right = x[i];
            _pad = y[i];
            _padSegment = i;
            break;
        }
    }

    private static (int, int) Control(double x, double y, double vx, double vy, int angle, int power) =>
        Fly(new Vector2((float)x, (float)y), new Vector2((float)vx, (float)vy), angle, power);

    private static (int, int) Select(double ax, double ay, int angle, int power, int limit, double weight, Vector2 pos = default, Vector2 vel = default, bool cave = false)
    {
        var best = double.PositiveInfinity;
        var result = (angle, power);
        var step = Math.Min(_policy.Step, 8 + Math.Clamp((int)((Math.Abs(vel.X) - 65) / 15), 0, 4));
        if (_policy.FullTurn)
        {
            // Recovery policies only: when the wanted thrust direction is far from the current angle
            // (for example a start that is tilted the wrong way), turn at the full 15 degrees per turn.
            var wanted = Math.Clamp(Math.Atan2(-ax, ay + G) * 180 / Math.PI, -limit, limit);
            if (Math.Abs(wanted - angle) > 2 * step) step = MaxTurn;
        }
        for (var pass = 0; pass < (cave ? 2 : 1); pass++)
        {
            for (var r = Math.Clamp(-limit, angle - step, angle + step); r <= Math.Clamp(limit, angle - step, angle + step); r++)
            {
                var rad = r * Math.PI / 180;
                var sin = Math.Sin(rad);
                var cos = Math.Cos(rad);
                for (var p = Math.Max(0, power - 1); p <= Math.Min(4, power + 1); p++)
                {
                    var dx = -p * sin - ax;
                    var dy = p * cos - G - ay;
                    var dr = r - angle;
                    var dp = p - power;
                    var score = dx * dx + weight * dy * dy + 0.008 * dr * dr + 0.035 * dp * dp + _policy.Smooth * (dr - _previousRate) * (dr - _previousRate);
                    if (score >= best) continue;
                    if (pass == 1) score += CollisionCost(pos, vel, new Vector2((float)(-p * sin), (float)(p * cos - G)));
                    if (score >= best) continue;
                    best = score;
                    result = (r, p);
                }
            }
            if (!cave || pass != 0) break;
            var a = result.Item1 * Math.PI / 180;
            var risk = CollisionCost(pos, vel, new Vector2((float)(-result.Item2 * Math.Sin(a)), (float)(result.Item2 * Math.Cos(a) - G)));
            if (risk == 0) break;
            best += risk;
        }
        _previousRate = result.Item1 - angle;
        return result;
    }

    private static void ChoosePolicy(double x, double y, double vx, double vy, int fuel, int angle, int power)
    {
        var timer = Stopwatch.StartNew();
        var best = double.NegativeInfinity;
        _fastStart = Math.Abs(vx) > 65 || Math.Abs(vy) > 24;
        var chosen = new Policy(50, 150, 34, 0, 0.5f, Smooth: 0);
        var seeds = SurfacePolicies(new Vector2((float)x, (float)y), new Vector2((float)vx, (float)vy), timer);
        var random = new Random(12345);
        var seen = new HashSet<Policy>();
        var recovery = false;
        var recoveryStart = 0;
        for (var i = 0; i < (_folded ? 180 : 220) && timer.ElapsedMilliseconds < 680; i++)
        {
            var prior = seeds[random.Next(seeds.Count)];
            var parent = i % 3 == 0 ? prior : chosen;
            // No landing among the first candidates: the normal family cannot land this start,
            // so the rest of the search uses the full turn rate (the seeds are tried again first).
            if (!recovery && i >= RecoveryAfter && double.IsNegativeInfinity(best))
            {
                recovery = true;
                recoveryStart = i;
                chosen = chosen with { FullTurn = true };
            }
            var policy = i < seeds.Count ? seeds[i]
                : recovery && i - recoveryStart < seeds.Count ? seeds[i - recoveryStart]
                : Vary(parent, random, i % 5 == 0 || double.IsNegativeInfinity(best));
            if (recovery) policy = policy with { FullTurn = true };
            if (!seen.Add(policy)) continue;
            _policy = policy;
            ResetPath();
            var value = Simulate(x, y, vx, vy, fuel, angle, power, timer, best);
            if (value <= best) continue;
            best = value;
            chosen = policy;
        }
        _policy = chosen;
        ResetPath();
    }

    private static List<Policy> SurfacePolicies(Vector2 start, Vector2 velocity, Stopwatch timer)
    {
        var routes = new List<(double score, Policy policy)>();
        var width = _right - _left;
        var count = Math.Clamp(width / 250 + 1, 3, 7);
        var edge = Math.Clamp(125f / width, 0.1f, 0.25f);
        var speed = Math.Abs(velocity.X);
        var fast = speed > 65 || Math.Abs(velocity.Y) > 24;
        var mainMargin = Math.Clamp((int)(width * 0.09 + Math.Min(speed, 120) * 0.25), 65, 160);
        for (var j = 0; j < count; j++)
        {
            var fraction = edge + (1 - edge * 2) * j / (count - 1);
            var roof = Bounds(new Vector2(_left + width * fraction, _pad + 60)).Item2;
            for (var k = 0; k < (roof < 2900 ? 4 : 3); k++)
            {
                if (timer.ElapsedMilliseconds >= 85) break;
                var margin = k == 1 || k == 2 ? mainMargin : Math.Max(35, mainMargin / 2);
                var p = new Policy(50, margin, 36, 0.36, fraction, Route: k == 2 ? 2 : 0, Entry: k == 3 ? 0.65f : 0);
                _policy = p;
                ResetPath();
                _turn = 1;
                Plan(start, ApproachPoint(p));
                var distance = 0.0;
                var ascent = 0.0;
                var longest = 0.0;
                var bends = 0.0;
                var previous = start;
                var direction = Vector2.Zero;
                var heading = 0.0;
                var valid = true;
                foreach (var point in _path)
                {
                    var delta = point - previous;
                    var length = delta.Length();
                    if (!Clear(previous, point, 0)) { valid = false; break; }
                    if (length > 1)
                    {
                        var unit = delta / length;
                        if (direction == Vector2.Zero) heading = Math.Max(0, -Vector2.Dot(unit, velocity));
                        else bends += 1 - Vector2.Dot(direction, unit);
                        direction = unit;
                    }
                    distance += length;
                    ascent += Math.Max(0, delta.Y);
                    longest = Math.Max(longest, Math.Abs(delta.X));
                    previous = point;
                }
                if (!valid) continue;
                var climb = ascent > 55 ? Math.Clamp(11 - (int)(ascent / 200) - (int)Math.Max(0, -velocity.Y / 8), 6, 14) : 50;
                var cruise = Math.Clamp((int)Math.Sqrt(2.6 * longest) + 15, 50, _folded ? 100 : 130);
                var descent = Math.Clamp((int)(30 + (start.Y - _pad) / 150 - bends * 0.7), 25, 42);
                var exit = Math.Clamp((int)Math.Sqrt(Math.Max(0, start.Y - _pad) * 0.8), 15, 35);
                p = p with
                {
                    ClimbTilt = climb, Cruise = cruise, Transit = descent, ExitSpeed = exit,
                    Response = fast ? 5 : bends > 0.5 ? 6 : 7, Step = fast ? 8 : 6,
                    Smooth = fast ? 0.004 : 0.008, Blend = bends > 0.12,
                    Descent = start.Y - _pad > 1600 ? 38 : 37, Coast = start.Y - _pad > 1600 ? 0.4 : 0.32, Look = fast ? 5 : 3
                };
                var stoppingX = Math.Clamp(start.X + velocity.X * speed / 6.4f, _left + 100, _right - 100);
                var landingBias = fast ? Math.Abs(_left + width * fraction - stoppingX) * 0.35 : 0;
                routes.Add((distance + ascent * 1.6 + bends * 140 + heading * 9 + landingBias, p));
            }
        }
        routes.Sort((a, b) => a.score.CompareTo(b.score));
        var seeds = new List<Policy>();
        if (routes.Count > 0) seeds.Add(routes[0].policy);
        seeds.Add(new Policy(50, 150, 34, 0, 0.5f, Smooth: 0));
        foreach (var r in routes)
        {
            var p = r.policy;
            seeds.Add(p);
            if (seeds.Count <= 8)
                seeds.Add(p with { ClimbTilt = p.ClimbTilt < 50 ? Math.Max(5, p.ClimbTilt - 3) : 50,
                    Transit = Math.Max(25, p.Transit - 6), ExitSpeed = Math.Max(0, p.ExitSpeed - 12), Response = 7, Step = 8, Smooth = 0.008 });
            if (fast && seeds.Count <= 15)
            {
                seeds.Add(p with { ClimbTilt = 50, Response = 4, Step = 12, Smooth = 0.004, Cruise = Math.Min(130, Math.Max(p.Cruise, (int)speed)) });
                seeds.Add(p with { Response = 4, Step = 10, Smooth = 0.008, Transit = Math.Max(25, p.Transit - 8), ExitSpeed = 10 });
            }
            else if (seeds.Count <= 14)
                seeds.Add(p with { Response = 5, Step = 8, Smooth = 0.004, Descent = 36, Coast = 0.32 });
            if (seeds.Count >= 30) break;
        }
        seeds.Add(new Policy(10, 70, 37, 0.36, 0.5f, 38, 80, 0, 3, 0, true, 28, 6));
        ResetPath();
        return seeds;
    }

    private static Vector2 ApproachPoint(Policy p)
    {
        var center = _left + (_right - _left) * p.Goal;
        var roof = Bounds(new Vector2(center, _pad + 60)).Item2;
        var baseY = Math.Min(_pad + 220, (roof + _pad) * 0.5f);
        return new Vector2(center, baseY + p.Entry * Math.Max(0, roof - p.Margin - baseY));
    }

    private static Policy Vary(Policy p, Random r, bool explore)
    {
        if (explore)
            return new Policy(r.Next(5) == 0 ? 50 : r.Next(5, 23), r.Next(35, 181),
                r.Next(34, 39), r.Next(0, 11) * 0.04, r.Next(18, 83) * 0.01f,
                r.Next(23, 41), r.Next(55, _folded ? 96 : 131), r.Next(2) * 2, r.Next(2, 7),
                r.Next(0, 9) * 0.1f, r.Next(2) == 0, r.Next(0, 35), r.Next(5, 10), r.Next(6, _fastStart ? 13 : 9), r.Next(1, 7) * 0.004);
        return r.Next(15) switch
        {
            0 => p with { Margin = Math.Clamp(p.Margin + r.Next(-25, 26), 25, 200) },
            1 => p with { Descent = Math.Clamp(p.Descent + r.Next(-2, 3), 33, 38), Coast = Math.Clamp(p.Coast + r.Next(-3, 4) * 0.04, 0, 0.44) },
            2 => p with { Goal = Math.Clamp(p.Goal + r.Next(-15, 16) * 0.01f, 0.15f, 0.85f) },
            3 => p with { Cruise = Math.Clamp((p.Cruise == 0 ? 65 : p.Cruise) + r.Next(-15, 16), 45, 130) },
            4 => p with { Margin = Math.Clamp(p.Margin + r.Next(-15, 16), 25, 200), Goal = Math.Clamp(p.Goal + r.Next(-12, 13) * 0.01f, 0.15f, 0.85f) },
            5 => p with { ClimbTilt = r.Next(5) == 0 ? 50 : Math.Clamp(p.ClimbTilt + r.Next(-4, 5), 5, 22) },
            6 => p with { Transit = Math.Clamp(p.Transit + r.Next(-5, 6), 20, 42) },
            7 => p with { Route = r.Next(2) * 2 },
            8 => p with { Entry = Math.Clamp(p.Entry + r.Next(-3, 4) * 0.1f, 0, 0.9f) },
            9 => p with { Blend = !p.Blend },
            10 => p with { ExitSpeed = Math.Clamp(p.ExitSpeed + r.Next(-8, 9), 0, 35) },
            11 => p with { Response = Math.Clamp(p.Response + r.Next(-2, 3), 4, 10) },
            12 => p with { Step = r.Next(6, _fastStart ? 13 : 9) },
            13 => p with { Smooth = Math.Clamp(p.Smooth + r.Next(-2, 3) * 0.004, 0, 0.024) },
            _ => p with { Look = Math.Clamp(p.Look + r.Next(-2, 3), 1, 8) }
        };
    }

    private static void ResetPath()
    {
        _path.Clear();
        _waypoint = _turn = _lastPlan = _previousRate = 0;
    }

    private static double Simulate(double x, double y, double vx, double vy, int fuel, int angle, int power, Stopwatch timer, double best)
    {
        var distance = 0.0;
        var jerk = 0.0;
        var previousChange = 0;
        var risk = 0.0;
        for (var i = 0; i < 500; i++)
        {
            if (timer.ElapsedMilliseconds >= 680 || fuel - distance * 0.025 - jerk * 0.04 - risk <= best) break;
            var oldAngle = angle;
            (angle, power) = Control(Math.Round(x), Math.Round(y), Math.Round(vx), Math.Round(vy), angle, power);
            var change = angle - oldAngle;
            jerk += Math.Abs(change - previousChange);
            previousChange = change;
            power = Math.Min(power, fuel);
            fuel -= power;
            var radians = angle * Math.PI / 180;
            var ax = -power * Math.Sin(radians);
            var ay = power * Math.Cos(radians) - G;
            var nx = x + vx + 0.5 * ax;
            var ny = y + vy + 0.5 * ay;
            vx += ax;
            vy += ay;
            distance += Math.Sqrt((nx - x) * (nx - x) + (ny - y) * (ny - y));
            var hit = Contact(new Vector2((float)x, (float)y), new Vector2((float)nx, (float)ny));
            if (hit >= 0)
                return hit == _padSegment && angle == 0 && Math.Abs(vx) <= 18 && vy >= -39
                    ? fuel - distance * 0.025 - jerk * 0.04 - (_fastStart ? 55 : 45) * jerk / (i + 1) - risk : double.NegativeInfinity;
            if (nx < 0 || nx > 6999 || ny < 0 || ny > 3000) break;
            if (nx < _left || nx > _right || ny > _pad + 100)
                risk += Math.Max(0, 35 - Clearance(new Vector2((float)nx, (float)ny))) * 0.025;
            x = nx;
            y = ny;
        }
        return double.NegativeInfinity;
    }

    private static int Contact(Vector2 a, Vector2 b)
    {
        var best = 2f;
        var hit = -1;
        for (var i = 1; i < _terrain.Length; i++)
        {
            var t = Intersection(a, b, _terrain[i - 1], _terrain[i]);
            if (t >= best) continue;
            best = t;
            hit = i;
        }
        return hit;
    }

    private static (int, int) Fly(Vector2 pos, Vector2 vel, int angle, int power)
    {
        var goal = ApproachPoint(_policy);
        _turn++;
        if (_path.Count == 0 || _waypoint >= _path.Count ||
            (_turn - _lastPlan >= 12 && !Clear(pos, _path[_waypoint], 0)))
        {
            _path.Clear();
            _waypoint = 0;
            Plan(pos, goal);
            _lastPlan = _turn;
        }
        var projected = pos + vel * _policy.Look;
        while (_waypoint + 1 < _path.Count && Clear(pos, _path[_waypoint + 1], _clearance * 0.85f) &&
               Clear(projected, _path[_waypoint + 1], _clearance * 0.75f)) _waypoint++;
        var target = _path.Count == 0 ? goal : _path[_waypoint];
        if (_policy.Blend && _waypoint + 1 < _path.Count)
        {
            var lo = 0f;
            var hi = 1f;
            for (var i = 0; i < 5; i++)
            {
                var f = (lo + hi) * 0.5f;
                var q = Vector2.Lerp(target, _path[_waypoint + 1], f);
                if (Clear(pos, q, _clearance * 0.85f) && Clear(projected, q, _clearance * 0.75f)) lo = f;
                else hi = f;
            }
            target = Vector2.Lerp(target, _path[_waypoint + 1], lo);
        }
        var dx = target.X - pos.X;
        var dy = target.Y - pos.Y;
        var alt = pos.Y - _pad;
        var inside = pos.X >= _left + 80 && pos.X <= _right - 80;
        var landing = inside && (alt <= 75 || Clear(pos, new Vector2(pos.X, _pad + 60), 25));
        var (floor, ceiling, left, right) = Bounds(pos);
        var crossing = false;
        var sx = Math.Sign(dx) * Math.Min(_policy.Cruise > 0 ? _policy.Cruise : 65, Math.Min(Math.Sqrt(2.6 * Math.Abs(dx)), Math.Abs(dx) / 7));
        var travel = Math.Max(10, Math.Max(Math.Abs(dx) / Math.Max(1, Math.Abs(sx)), Math.Abs(dy) / (dy < 0 ? _policy.Transit : 16)));
        var tx = dx / travel;
        var ty = dy / travel;
        if (!landing)
        {
            var look = pos + new Vector2(vel.X * 10, 0);
            if (Inside(look)) floor = Math.Max(floor, Bounds(look).Item1);
            if (target.X < _left && dx < -200 || target.X > _right && dx > 200)
            {
                for (var d = 400; d <= 1600; d += 400)
                {
                    var ahead = pos + new Vector2(Math.Clamp(dx, -d, d), 0);
                    if (Inside(ahead)) floor = Math.Max(floor, Bounds(ahead).Item1);
                }
                crossing = floor > _pad + 500 && pos.Y - floor < 1300;
            }
            var bottom = Math.Max(0, pos.Y - floor - 90);
            var top = Math.Max(0, ceiling - pos.Y - 75);
            var exit = _waypoint + 1 >= _path.Count && Clear(pos, goal, 25) ? _policy.ExitSpeed : 0;
            ty = Math.Clamp(ty, -Math.Sqrt(0.40 * bottom + exit * exit), Math.Sqrt(4 * top));
            if (vel.X * dx < 0 && Math.Abs(vel.X) > 10) ty = Math.Max(ty, -6);
            if (crossing) ty = Math.Max(ty, Math.Clamp((floor + 400 - pos.Y) / 20, -1, 12));
            if (dy < 0 && _waypoint + 1 < _path.Count && _path[_waypoint + 1].Y > target.Y - 100)
                ty = Math.Max(ty, -Math.Sqrt(0.43 * Math.Abs(dy)));
            if (dy > 100 && Math.Abs(vel.X) < 20 && vel.Y < -2)
                tx *= Math.Clamp(1 + (dy - vel.Y * vel.Y / (2 * (4 - G))) / 300, 0, 1);
        }
        else
        {
            var stop = pos.X + vel.X * Math.Abs(vel.X) / 3.2f;
            if (stop > _left + 80 && stop < _right - 80) tx = 0;
            ty = Math.Abs(vel.X) < 18 ? -Math.Sqrt(_policy.Descent * _policy.Descent + _policy.Coast * Math.Max(0, alt)) : Math.Max(-30, -alt / (Math.Abs(vel.X) / 1.7 + 12));
        }
        tx = Math.Clamp(tx, -Math.Sqrt(3 * Math.Max(0, pos.X - left - 80)),
                             Math.Sqrt(3 * Math.Max(0, right - pos.X - 80)));
        var response = _fastStart && Math.Abs(vel.X) <= 65 && Math.Abs(vel.Y) <= 25 ? Math.Max(6, _policy.Response) : _policy.Response;
        var ax = Math.Clamp((tx - vel.X) / response, -3.2, 3.2);
        var ay = Math.Clamp((ty - vel.Y) / response, -2.2, 4 - G);
        var weight = 3 + Math.Max(0, ty - vel.Y) * 0.65;
        if (!landing)
        {
            var reserve = pos.Y - floor - 100 - Math.Pow(Math.Max(0, -vel.Y), 2) / (2 * (4 - G));
            weight += Math.Clamp((200 - reserve) / 15, 0, 40);
            if (crossing && vel.Y < 0) weight += 15 + Math.Max(0, -vel.Y);
            if (vel.X > 0 && vel.X * vel.X / 3.2 > right - pos.X - 110 ||
                vel.X < 0 && vel.X * vel.X / 3.2 > pos.X - left - 110) weight = Math.Min(weight, 2);
        }
        var limit = 50;
        if (!landing && dy > 70 && vel.Y < Math.Min(10, ty) &&
            !(vel.X > 0 && vel.X * vel.X / 3.2 > right - pos.X - 150 ||
              vel.X < 0 && vel.X * vel.X / 3.2 > pos.X - left - 150))
            limit = _policy.ClimbTilt;
        if (!landing && vel.X * ax < 0 && vel.X * vel.X / 5 > (vel.X > 0 ? 6999 - pos.X : pos.X) - 180)
        {
            limit = 70;
            weight = Math.Min(weight, 0.4);
        }
        if (landing && Math.Abs(vel.X) <= 18 && alt < Math.Max(115, -vel.Y * (Math.Abs(angle) / (double)Math.Min(8, _policy.Step) + 2)))
        {
            var touch = pos.X + vel.X * alt / Math.Max(8, -vel.Y);
            if (touch > _left + 15 && touch < _right - 15)
            {
                limit = 0;
                ax = 0;
                weight = 5;
            }
        }
        return Select(ax, ay, angle, power, limit, weight, pos, vel, !landing);
    }

    private static void Plan(Vector2 start, Vector2 goal)
    {
        var key = (start, goal, _policy.Margin, _policy.Route == 2 ? 2 : 0);
        if (_turn == 1 && _routes.TryGetValue(key, out var route))
        {
            _clearance = route.Item1;
            _path.AddRange(route.Item2);
            return;
        }
        foreach (var margin in new[] { (float)_policy.Margin, Math.Min(100, _policy.Margin), 65f, 30f, 0f })
        {
            _clearance = margin;
            if (Clear(start, goal, margin)) { _path.Add(goal); break; }
            if (VisibilityPath(start, goal, margin)) break;
        }
        if (_path.Count == 0) _path.Add(goal);
        if (_turn == 1) _routes[key] = (_clearance, _path.ToArray());
    }

    private static bool VisibilityPath(Vector2 start, Vector2 goal, float margin)
    {
        var nodes = new List<Vector2> { start, goal };
        for (var i = 1; i + 1 < _terrain.Length; i++)
        {
            var p = _terrain[i];
            if (Cross(p - _terrain[i - 1], _terrain[i + 1] - p) >= 0) continue;
            for (var ring = 0; ring < 2; ring++)
            for (var k = 0; k < 12; k++)
            {
                var a = k * Math.PI / 6;
                var q = p + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (margin * (1.2f + 0.65f * ring) + 12);
                if (Inside(q) && Clearance(q) >= margin) nodes.Add(q);
            }
        }
        var cost = new float[nodes.Count];
        var parent = new int[nodes.Count];
        Array.Fill(cost, float.PositiveInfinity);
        Array.Fill(parent, -1);
        var queue = new PriorityQueue<int, float>();
        var climb = _policy.Route == 2 ? 1.5f : 0;
        cost[0] = 0;
        queue.Enqueue(0, Vector2.Distance(start, goal) + Math.Max(0, goal.Y - start.Y) * climb);
        while (queue.TryDequeue(out var u, out var priority))
        {
            if (priority > cost[u] + Vector2.Distance(nodes[u], goal) + Math.Max(0, goal.Y - nodes[u].Y) * climb + 0.1f) continue;
            if (u == 1) break;
            for (var v = 1; v < nodes.Count; v++)
            {
                if (v == u) continue;
                var next = cost[u] + Vector2.Distance(nodes[u], nodes[v]) + Math.Max(0, nodes[v].Y - nodes[u].Y) * climb;
                if (next >= cost[v] || !Clear(nodes[u], nodes[v], margin)) continue;
                cost[v] = next;
                parent[v] = u;
                queue.Enqueue(v, next + Vector2.Distance(nodes[v], goal) + Math.Max(0, goal.Y - nodes[v].Y) * climb);
            }
        }
        if (parent[1] < 0) return false;
        for (var i = 1; i != 0; i = parent[i]) _path.Add(nodes[i]);
        _path.Reverse();
        return true;
    }

    private static bool Inside(Vector2 p)
    {
        if (p.X < 0 || p.X > 6999 || p.Y < 0 || p.Y > 3000) return false;
        var inside = true;
        for (var i = 1; i < _terrain.Length; i++)
        {
            var a = _terrain[i - 1];
            var b = _terrain[i];
            if ((a.X > p.X) != (b.X > p.X) && a.Y + (b.Y - a.Y) * (p.X - a.X) / (b.X - a.X) > p.Y)
                inside = !inside;
        }
        return inside;
    }

    private static float Clearance(Vector2 p)
    {
        var d = Math.Min(Math.Min(p.X, 6999 - p.X), Math.Min(p.Y, 3000 - p.Y));
        if (d <= 0) return d;
        d *= d;
        for (var i = 1; i < _terrain.Length; i++) d = Math.Min(d, DistanceSquared(p, _terrain[i - 1], _terrain[i]));
        return MathF.Sqrt(d);
    }

    private static float DistanceSquared(Vector2 p, Vector2 a, Vector2 b)
    {
        var d = b - a;
        return Vector2.DistanceSquared(p, a + d * Math.Clamp(Vector2.Dot(p - a, d) / Math.Max(1, d.LengthSquared()), 0, 1));
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static float Intersection(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        var u = b - a;
        var v = d - c;
        var den = Cross(u, v);
        if (Math.Abs(den) < 0.00001f) return 2;
        var t = Cross(c - a, v) / den;
        var s = Cross(c - a, u) / den;
        return t >= 0 && t <= 1 && s >= 0 && s <= 1 ? t : 2;
    }

    private static bool Clear(Vector2 a, Vector2 b, float margin)
    {
        if (!Inside(a) || !Inside(b)) return false;
        for (var i = 1; i < _terrain.Length; i++)
        {
            var c = _terrain[i - 1];
            var d = _terrain[i];
            if (Intersection(a, b, c, d) <= 1 || Math.Min(Math.Min(DistanceSquared(a, c, d), DistanceSquared(b, c, d)),
                Math.Min(DistanceSquared(c, a, b), DistanceSquared(d, a, b))) <= margin * margin) return false;
        }
        return true;
    }

    private static (float, float, float, float) Bounds(Vector2 p)
    {
        var floor = 0f;
        var ceiling = 3000f;
        var left = 0f;
        var right = 6999f;
        for (var i = 1; i < _terrain.Length; i++)
        {
            var a = _terrain[i - 1];
            var b = _terrain[i];
            if ((a.X > p.X) != (b.X > p.X))
            {
                var y = a.Y + (b.Y - a.Y) * (p.X - a.X) / (b.X - a.X);
                if (y < p.Y) floor = Math.Max(floor, y);
                else ceiling = Math.Min(ceiling, y);
            }
            if ((a.Y > p.Y) != (b.Y > p.Y))
            {
                var x = a.X + (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y);
                if (x < p.X) left = Math.Max(left, x);
                else right = Math.Min(right, x);
            }
        }
        return (floor, ceiling, left, right);
    }

    private static double CollisionCost(Vector2 pos, Vector2 vel, Vector2 acc)
    {
        var score = 0.0;
        var last = pos;
        for (var t = 2; t <= 12; t += 2)
        {
            var p = pos + vel * t + acc * (0.5f * t * t);
            var d = Math.Max(0, 65 - Clearance(p));
            score += d * d / (t * 30);
            if (!Inside(p) || Contact(last, p) >= 0) score += 10000.0 / t;
            last = p;
        }
        return score;
    }
}
