using System.Text.RegularExpressions;

namespace ContentFlow.Application.Common;

public static partial class MentionParser
{
    [GeneratedRegex(@"(?<![\p{L}\p{N}._-])@([\p{L}\p{N}_-]+(?:\.[\p{L}\p{N}_-]+)*)", RegexOptions.CultureInvariant)]
    private static partial Regex MentionRegex();

    public static IReadOnlyList<string> ExtractUserNames(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        var userNames = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in MentionRegex().Matches(content))
        {
            var userName = match.Groups[1].Value;
            if (seen.Add(userName))
            {
                userNames.Add(userName);
            }
        }

        return userNames;
    }
}
