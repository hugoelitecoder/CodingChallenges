using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public class Solution
{
    public static void Main(string[] args)
    {
        var companyCount = int.Parse(Console.ReadLine().Trim());
        var tracker = new AttackTracker();
        for (var i = 0; i < companyCount; i++)
        {
            var parts = Console.ReadLine().Trim().Split(':');
            tracker.AddCompany(parts[0], int.Parse(parts[1]));
        }
        var attackCount = int.Parse(Console.ReadLine().Trim());
        for (var i = 0; i < attackCount; i++)
        {
            var parts = Console.ReadLine().Trim().Split(':');
            tracker.Record(new Attack(parts[0], AttackStages.FromCode(parts[1]), long.Parse(parts[2])));
        }
        var output = new StringBuilder();
        foreach (var (company, status) in tracker.Statuses())
        {
            output.AppendLine($"{company}:{status}");
        }
        Console.Write(output.ToString());
    }
}

public enum AttackStage
{
    PortScanning,
    BruteForce,
    MalwareInstallation,
}

public enum AttackStatus
{
    Hacked,
    Blocked,
}

public readonly record struct Attack(string Company, AttackStage Stage, long Strength);

public static class AttackStages
{
    public const int COUNT = 3;

    public static AttackStage FromCode(string code)
    {
        switch (code)
        {
            case "ps":
                return AttackStage.PortScanning;
            case "bf":
                return AttackStage.BruteForce;
            default:
                return AttackStage.MalwareInstallation;
        }
    }
}

public static class Firewall
{
    public static long[] BlockingThresholds(int protectionLevel)
    {
        if (protectionLevel >= 7)
        {
            return new[] { 10000L, long.MaxValue, long.MaxValue };
        }
        if (protectionLevel >= 5)
        {
            return new[] { 0L, 5000L, 3000L };
        }
        return new[] { 0L, 500L, 1000L };
    }
}

public class AttackTracker
{
    private readonly List<string> _companies = new List<string>();
    private readonly Dictionary<string, int> _levels = new Dictionary<string, int>();
    private readonly Dictionary<string, long[]> _strengths = new Dictionary<string, long[]>();

    public void AddCompany(string name, int protectionLevel)
    {
        _companies.Add(name);
        _levels[name] = protectionLevel;
        _strengths[name] = new long[AttackStages.COUNT];
    }

    public void Record(Attack attack)
    {
        _strengths[attack.Company][(int)attack.Stage] += attack.Strength;
    }

    public AttackStatus StatusOf(string company)
    {
        var thresholds = Firewall.BlockingThresholds(_levels[company]);
        for (var stage = 0; stage < AttackStages.COUNT; stage++)
        {
            if (_strengths[company][stage] < thresholds[stage])
            {
                return AttackStatus.Blocked;
            }
        }
        return AttackStatus.Hacked;
    }

    public IEnumerable<(string Company, AttackStatus Status)> Statuses()
    {
        foreach (var company in _companies)
        {
            yield return (company, StatusOf(company));
        }
    }
}
