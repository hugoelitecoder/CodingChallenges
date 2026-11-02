using System;
using System.Linq;
using System.Collections.Generic;

public class Solution
{
    public static void Main(string[] args)
    {
        var count = int.Parse(Console.ReadLine().Trim());
        var jobs = new List<Job>();
        for (var i = 0; i < count; i++)
        {
            var parts = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(long.Parse).ToArray();
            jobs.Add(new Job(parts[0], parts[1]));
        }
        var schedule = WeightedCompletionScheduler.Schedule(jobs);
        Console.WriteLine(string.Join(" ", schedule.Order.Select(i => i + 1)));
        Console.WriteLine(schedule.TotalCost);
    }
}

public readonly record struct Job(long Duration, long Weight);

public readonly record struct ScheduleResult(int[] Order, long TotalCost);

public static class WeightedCompletionScheduler
{
    public static ScheduleResult Schedule(IReadOnlyList<Job> jobs)
    {
        var order = Enumerable.Range(0, jobs.Count).ToArray();
        Array.Sort(order, (a, b) =>
        {
            var left = jobs[a].Duration * jobs[b].Weight;
            var right = jobs[b].Duration * jobs[a].Weight;
            if (left != right)
            {
                return left.CompareTo(right);
            }
            return a.CompareTo(b);
        });
        var elapsed = 0L;
        var total = 0L;
        foreach (var index in order)
        {
            elapsed += jobs[index].Duration;
            total += elapsed * jobs[index].Weight;
        }
        return new ScheduleResult(order, total);
    }
}
