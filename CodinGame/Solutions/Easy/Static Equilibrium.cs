using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

public class Solution
{
    public static void Main(string[] args)
    {
        var forceCount = int.Parse(Console.ReadLine().Trim());
        var forces = new List<AxisForce>();
        for (var i = 0; i < forceCount; i++)
        {
            var parts = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            forces.Add(new AxisForce(long.Parse(parts[0]), Enum.Parse<Direction>(parts[1], true)));
        }
        var balance = Equilibrium.BalancingForce(forces);
        Console.WriteLine(balance.Magnitude.ToString("F2", CultureInfo.InvariantCulture));
        Console.WriteLine(balance.AngleDegrees.ToString("F2", CultureInfo.InvariantCulture));
    }
}

public enum Direction
{
    Right,
    Up,
    Left,
    Down,
}

public readonly record struct AxisForce(long Magnitude, Direction Direction);

public readonly record struct PolarVector(double Magnitude, double AngleDegrees)
{
    public static PolarVector FromCartesian(double x, double y)
    {
        if (x == 0 && y == 0)
        {
            return new PolarVector(0.0, 0.0);
        }
        var angle = Math.Atan2(y, x) * 180.0 / Math.PI;
        if (angle < 0)
        {
            angle += 360.0;
        }
        return new PolarVector(Math.Sqrt(x * x + y * y), angle);
    }
}

public static class Equilibrium
{
    public static PolarVector BalancingForce(IEnumerable<AxisForce> forces)
    {
        var sumX = 0L;
        var sumY = 0L;
        foreach (var force in forces)
        {
            switch (force.Direction)
            {
                case Direction.Right:
                    sumX += force.Magnitude;
                    break;
                case Direction.Left:
                    sumX -= force.Magnitude;
                    break;
                case Direction.Up:
                    sumY += force.Magnitude;
                    break;
                case Direction.Down:
                    sumY -= force.Magnitude;
                    break;
            }
        }
        return PolarVector.FromCartesian(-sumX, -sumY);
    }
}
