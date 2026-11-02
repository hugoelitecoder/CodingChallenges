using System;
using System.Collections.Generic;
using System.IO;

public class Solution
{
    public static void Main()
    {
        var files = new Dictionary<string, int>(StringComparer.Ordinal);
        var n = int.Parse(Console.ReadLine());
        while (n-- > 0)
        {
            var parts = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            files.Add(parts[0], int.Parse(parts[1]));
        }
        Console.ReadLine();
        var goals = Console.ReadLine().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var makefile = new MakefileEngine();
        n = int.Parse(Console.ReadLine());
        while (n-- > 0)
            makefile.AddLine(Console.ReadLine());
        makefile.Build(files, goals, Console.Out);
    }
}

public sealed class MakefileEngine
{
    private const char ActionPrefix = '\t';
    private const char CommentPrefix = '#';
    private const char RuleSeparator = ':';
    private const string TargetMacro = "$@";
    private const string FirstMacro = "$<";
    private const string AllMacro = "$^";
    private const string CircularMessage = "[Circular dependencies detected]";
    private const string CompleteMessage = "[Build complete]";

    private readonly Dictionary<string, Target> _targets = new(StringComparer.Ordinal);
    private Target _current;
    private string[] _currentPrerequisites = Array.Empty<string>();

    public void AddLine(string line)
    {
        var isAction = line.Length > 0 && line[0] == ActionPrefix;
        var comment = line.IndexOf(CommentPrefix);
        if (comment >= 0)
            line = line[..comment];
        line = line.Trim();
        if (line.Length == 0)
            return;
        if (isAction)
        {
            _current.Actions.Add((Split(line), _currentPrerequisites));
            return;
        }
        var separator = line.IndexOf(RuleSeparator);
        var name = line[..separator].Trim();
        if (!_targets.TryGetValue(name, out var target))
        {
            target = new Target();
            _targets.Add(name, target);
        }
        var prerequisites = Split(line[(separator + 1)..]);
        var unique = new HashSet<string>(StringComparer.Ordinal);
        var count = 0;
        for (var i = 0; i < prerequisites.Length; i++)
        {
            var prerequisite = prerequisites[i];
            if (!unique.Add(prerequisite))
                continue;
            prerequisites[count++] = prerequisite;
            target.Dependencies.Add(prerequisite);
        }
        if (count != prerequisites.Length)
            Array.Resize(ref prerequisites, count);
        _current = target;
        _currentPrerequisites = prerequisites;
    }

    public bool Build(
        IDictionary<string, int> fileTimes,
        IEnumerable<string> goals,
        TextWriter output)
    {
        if (HasCycle())
        {
            output.WriteLine(CircularMessage);
            return false;
        }
        var nextTime = 1;
        foreach (var fileTime in fileTimes.Values)
            if (fileTime >= nextTime)
                nextTime = fileTime + 1;
        foreach (var goal in goals)
            BuildTarget(goal, fileTimes, output, ref nextTime);
        output.WriteLine(CompleteMessage);
        return true;
    }

    private bool HasCycle()
    {
        foreach (var target in _targets.Values)
        {
            target.State = 0;
            target.Done = false;
        }
        foreach (var target in _targets.Values)
            if (target.State == 0 && Visit(target))
                return true;
        return false;
    }

    private bool Visit(Target target)
    {
        target.State = 1;
        foreach (var dependency in target.Dependencies)
        {
            if (!_targets.TryGetValue(dependency, out var next))
                continue;
            if (next.State == 1 || next.State == 0 && Visit(next))
                return true;
        }
        target.State = 2;
        return false;
    }

    private void BuildTarget(
        string name,
        IDictionary<string, int> fileTimes,
        TextWriter output,
        ref int nextTime)
    {
        if (!_targets.TryGetValue(name, out var target) || target.Done)
            return;
        foreach (var dependency in target.Dependencies)
            BuildTarget(dependency, fileTimes, output, ref nextTime);
        var rebuild = !fileTimes.TryGetValue(name, out var targetTime);
        if (!rebuild)
        {
            foreach (var dependency in target.Dependencies)
            {
                if (targetTime > fileTimes[dependency])
                    continue;
                rebuild = true;
                break;
            }
        }
        if (rebuild)
        {
            foreach (var action in target.Actions)
                WriteAction(output, name, action);
            fileTimes[name] = nextTime++;
        }
        target.Done = true;
    }

    private static void WriteAction(
        TextWriter output,
        string target,
        (string[] Tokens, string[] Prerequisites) action)
    {
        var first = true;
        foreach (var token in action.Tokens)
        {
            if (token == AllMacro)
            {
                foreach (var prerequisite in action.Prerequisites)
                    WriteToken(output, prerequisite, ref first);
                continue;
            }
            var value = token == TargetMacro
                ? target
                : token == FirstMacro
                    ? action.Prerequisites[0]
                    : token;
            WriteToken(output, value, ref first);
        }
        output.WriteLine();
    }

    private static void WriteToken(TextWriter output, string token, ref bool first)
    {
        if (!first)
            output.Write(' ');
        output.Write(token);
        first = false;
    }

    private static string[] Split(string value)
    {
        return value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
    }

    private sealed class Target
    {
        public readonly SortedSet<string> Dependencies = new(StringComparer.Ordinal);
        public readonly List<(string[] Tokens, string[] Prerequisites)> Actions = new();
        public byte State;
        public bool Done;
    }
}