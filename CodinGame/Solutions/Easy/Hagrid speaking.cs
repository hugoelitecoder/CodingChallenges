using System;
using System.Text.RegularExpressions;

public class Solution
{
    public static void Main()
    {
        var translator = new HagridTranslator();
        var n = int.Parse(Console.ReadLine());
        while (n-- > 0)
            Console.WriteLine(translator.Transform(Console.ReadLine()));
    }
}

public sealed class HagridTranslator
{
    private static readonly Regex Speaker = new(@"(?<![A-Za-z])Hagrid(?![A-Za-z])");
    private static readonly Regex Words = new(@"[A-Za-z]+(?:['-]+[A-Za-z]+)*");

    public string Transform(string line)
    {
        var start = line.IndexOf('"');
        var end = line.LastIndexOf('"');
        if (start < 0 || start == end)
            return line;
        if (!Speaker.IsMatch(line.Remove(start, end - start + 1)))
            return line;
        var speech = Words.Replace(line[(start + 1)..end], TransformWord);
        return line[..(start + 1)] + speech + line[end..];
    }

    private static string TransformWord(Match match)
    {
        var word = match.Value;
        if (word.Contains('\'') || word.Contains('-'))
            return word;
        var replacement = word.ToLowerInvariant() switch
        {
            "you" => "yeh",
            "to" => "ter",
            "and" => "an'",
            "me" => "meh",
            _ => null
        };
        if (replacement != null)
        {
            var chars = replacement.ToCharArray();
            for (var i = 0; i < chars.Length; i++)
                if (char.IsUpper(word[Math.Min(i, word.Length - 1)]))
                    chars[i] = char.ToUpperInvariant(chars[i]);
            return new string(chars);
        }
        if (word.Length <= 2)
            return word;
        var result = word.ToCharArray();
        if (char.ToLowerInvariant(result[0]) == 'h')
            result[0] = '\'';
        if ("ftdg".Contains(char.ToLowerInvariant(result[^1])))
            result[^1] = '\'';
        return new string(result);
    }
}