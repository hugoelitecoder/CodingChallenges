using System;
using System.Linq;
using System.Collections.Generic;
using System.Text;

public class Solution
{
    public static void Main(string[] args)
    {
        var lineCount = int.Parse(Console.ReadLine().Trim());
        var sanitizer = new LogSanitizer(new LogSanitizerOptions());
        var output = new StringBuilder();
        for (var i = 0; i < lineCount; i++)
        {
            var line = Console.ReadLine() ?? string.Empty;
            output.AppendLine(sanitizer.Sanitize(line));
        }
        Console.Write(output.ToString());
    }
}

public sealed record LogSanitizerOptions(
    string Key = "token",
    string CardMask = "[CARD_REDACTED]",
    string TokenMask = "[TOKEN_REDACTED]",
    int CardGroups = 4,
    int CardGroupLength = 4,
    char CardSeparator = '-',
    char KeySeparator = '=');

public class LogSanitizer
{
    private readonly LogSanitizerOptions _options;

    public LogSanitizer(LogSanitizerOptions options)
    {
        _options = options;
    }

    public string Sanitize(string line)
    {
        var spans = AlphanumericTokenizer.Tokenize(line);
        var count = spans.Count;
        var tokens = spans.Select(span => span.TextOf(line)).ToArray();
        var followedByKeySeparator = new bool[count];
        var keyWithValue = new bool[count];
        for (var i = 0; i < count; i++)
        {
            followedByKeySeparator[i] = tokens[i] == _options.Key && spans[i].End < line.Length && line[spans[i].End] == _options.KeySeparator;
            keyWithValue[i] = followedByKeySeparator[i] && i + 1 < count && spans[i + 1].Start == spans[i].End + 1;
        }
        var inChain = new bool[count];
        for (var i = 0; i + 1 < count; i++)
        {
            if (keyWithValue[i] && tokens[i + 1] == _options.Key && followedByKeySeparator[i + 1])
            {
                inChain[i] = true;
                inChain[i + 1] = true;
            }
        }
        var tokenValue = new bool[count];
        for (var i = 0; i < count; i++)
        {
            if (keyWithValue[i] && !inChain[i])
            {
                tokenValue[i + 1] = true;
            }
        }
        var cardStart = new bool[count];
        var index = 0;
        while (index < count)
        {
            if (!IsCardGroup(tokens[index]) || tokenValue[index])
            {
                index++;
                continue;
            }
            var runEnd = index;
            while (runEnd + 1 < count && IsCardGroup(tokens[runEnd + 1]) && !tokenValue[runEnd + 1] && spans[runEnd + 1].Start == spans[runEnd].End + 1 && line[spans[runEnd].End] == _options.CardSeparator)
            {
                runEnd++;
            }
            if (runEnd - index + 1 == _options.CardGroups)
            {
                cardStart[index] = true;
            }
            index = runEnd + 1;
        }
        var result = new StringBuilder();
        var cursor = 0;
        for (var i = 0; i < count; i++)
        {
            if (tokenValue[i])
            {
                result.Append(line, cursor, spans[i].Start - cursor);
                result.Append(_options.TokenMask);
                cursor = spans[i].End;
            }
            else if (cardStart[i])
            {
                result.Append(line, cursor, spans[i].Start - cursor);
                result.Append(_options.CardMask);
                cursor = spans[i + _options.CardGroups - 1].End;
            }
        }
        result.Append(line, cursor, line.Length - cursor);
        return result.ToString();
    }

    private bool IsCardGroup(string token)
    {
        return token.Length == _options.CardGroupLength && token.All(AlphanumericTokenizer.IsAsciiDigit);
    }
}

public readonly record struct TextSpan(int Start, int End)
{
    public int Length => End - Start;

    public string TextOf(string text)
    {
        return text.Substring(Start, Length);
    }
}

public static class AlphanumericTokenizer
{
    public static List<TextSpan> Tokenize(string text)
    {
        var spans = new List<TextSpan>();
        var position = 0;
        while (position < text.Length)
        {
            if (IsAsciiAlphanumeric(text[position]))
            {
                var start = position;
                while (position < text.Length && IsAsciiAlphanumeric(text[position]))
                {
                    position++;
                }
                spans.Add(new TextSpan(start, position));
            }
            else
            {
                position++;
            }
        }
        return spans;
    }

    public static bool IsAsciiDigit(char c)
    {
        return c >= '0' && c <= '9';
    }

    public static bool IsAsciiAlphanumeric(char c)
    {
        return IsAsciiDigit(c) || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
    }
}
