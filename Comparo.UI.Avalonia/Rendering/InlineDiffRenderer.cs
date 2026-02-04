using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Rendering;

public class InlineDiffSegment
{
    public string Text { get; set; } = string.Empty;
    public ChangeType ChangeType { get; set; }
    public int StartIndex { get; set; }
    public int EndIndex { get; set; }

    public InlineDiffSegment(string text, ChangeType changeType, int startIndex, int endIndex)
    {
        Text = text;
        ChangeType = changeType;
        StartIndex = startIndex;
        EndIndex = endIndex;
    }
}

public class InlineDiffRenderer
{
    private readonly IDiffColorScheme _colorScheme;

    public InlineDiffRenderer(IDiffColorScheme colorScheme)
    {
        _colorScheme = colorScheme;
    }

    public List<InlineDiffSegment> ComputeCharacterDiff(string oldText, string newText)
    {
        var segments = new List<InlineDiffSegment>();

        if (oldText == newText)
        {
            segments.Add(new InlineDiffSegment(oldText, ChangeType.Unchanged, 0, oldText.Length));
            return segments;
        }

        var lcs = LongestCommonSubsequence(oldText, newText);
        segments.AddRange(BuildSegmentsFromLCS(oldText, newText, lcs));

        return segments;
    }

    public FormattedText RenderInlineDiff(string oldText, string newText, double fontSize, Typeface typeface, IBrush defaultForeground)
    {
        var segments = ComputeCharacterDiff(oldText, newText);
        var formattedText = new FormattedText(
            newText,
            System.Globalization.CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            defaultForeground);

        foreach (var segment in segments)
        {
            var color = segment.ChangeType switch
            {
                ChangeType.Added => _colorScheme.Added,
                ChangeType.Deleted => _colorScheme.Removed,
                ChangeType.Modified => _colorScheme.Modified,
                ChangeType.Reordered => _colorScheme.Reordered,
                _ => Colors.Transparent
            };

            if (color != Colors.Transparent)
            {
                formattedText.SetForegroundBrush(new SolidColorBrush(color), segment.StartIndex, segment.EndIndex - segment.StartIndex);
            }
        }

        return formattedText;
    }

    private List<InlineDiffSegment> BuildSegmentsFromLCS(string oldText, string newText, string lcs)
    {
        var segments = new List<InlineDiffSegment>();
        int i = 0, j = 0, k = 0;

        while (i < oldText.Length || j < newText.Length)
        {
            if (k < lcs.Length && oldText[i] == lcs[k] && newText[j] == lcs[k])
            {
                var unchangedStart = j;
                var unchangedLength = 1;

                while (k < lcs.Length && i < oldText.Length && j < newText.Length && 
                       oldText[i] == lcs[k] && newText[j] == lcs[k])
                {
                    i++;
                    j++;
                    k++;
                    unchangedLength++;
                }

                segments.Add(new InlineDiffSegment(
                    newText.Substring(unchangedStart, unchangedLength),
                    ChangeType.Unchanged,
                    unchangedStart,
                    unchangedStart + unchangedLength));
            }
            else
            {
                var deletedStart = i;
                var deletedLength = 0;

                while (i < oldText.Length && (k >= lcs.Length || oldText[i] != lcs[k]))
                {
                    i++;
                    deletedLength++;
                }

                if (deletedLength > 0)
                {
                    segments.Add(new InlineDiffSegment(
                        oldText.Substring(deletedStart, deletedLength),
                        ChangeType.Deleted,
                        deletedStart,
                        deletedStart + deletedLength));
                }

                var addedStart = j;
                var addedLength = 0;

                while (j < newText.Length && (k >= lcs.Length || newText[j] != lcs[k]))
                {
                    j++;
                    addedLength++;
                }

                if (addedLength > 0)
                {
                    segments.Add(new InlineDiffSegment(
                        newText.Substring(addedStart, addedLength),
                        ChangeType.Added,
                        addedStart,
                        addedStart + addedLength));
                }
            }
        }

        return segments;
    }

    private string LongestCommonSubsequence(string a, string b)
    {
        var m = a.Length;
        var n = b.Length;
        var dp = new int[m + 1, n + 1];

        for (int i = 1; i <= m; i++)
        {
            for (int j = 1; j <= n; j++)
            {
                if (a[i - 1] == b[j - 1])
                {
                    dp[i, j] = dp[i - 1, j - 1] + 1;
                }
                else
                {
                    dp[i, j] = Math.Max(dp[i - 1, j], dp[i, j - 1]);
                }
            }
        }

        var lcs = new char[dp[m, n]];
        int index = lcs.Length - 1;
        int x = m, y = n;

        while (x > 0 && y > 0)
        {
            if (a[x - 1] == b[y - 1])
            {
                lcs[index--] = a[x - 1];
                x--;
                y--;
            }
            else if (dp[x - 1, y] > dp[x, y - 1])
            {
                x--;
            }
            else
            {
                y--;
            }
        }

        return new string(lcs);
    }
}
