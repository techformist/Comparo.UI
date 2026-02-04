using System.Collections.Generic;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Rendering;

public class JsonInlineHighlighter
{
    private readonly InlineDiffRenderer _diffRenderer;

    public JsonInlineHighlighter(InlineDiffRenderer diffRenderer)
    {
        _diffRenderer = diffRenderer;
    }

    public List<InlineDiffSegment> HighlightJsonChanges(string oldLine, string newLine)
    {
        var segments = new List<InlineDiffSegment>();

        if (string.IsNullOrWhiteSpace(oldLine) && string.IsNullOrWhiteSpace(newLine))
        {
            return segments;
        }

        try
        {
            var oldToken = ParseJsonValue(oldLine);
            var newToken = ParseJsonValue(newLine);

            if (oldToken != null && newToken != null)
            {
                return HighlightJsonValueDifferences(oldToken, newToken, oldLine, newLine);
            }
        }
        catch
        {
        }

        return _diffRenderer.ComputeCharacterDiff(oldLine, newLine);
    }

    private JToken? ParseJsonValue(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        var match = Regex.Match(line.Trim(), @"^""?(\w+)""?\s*:\s*(.+)$");
        if (match.Success)
        {
            try
            {
                return JToken.Parse(match.Groups[2].Value.Trim());
            }
            catch
            {
                return new JValue(match.Groups[2].Value.Trim());
            }
        }

        return null;
    }

    private List<InlineDiffSegment> HighlightJsonValueDifferences(JToken oldToken, JToken newToken, string oldLine, string newLine)
    {
        var segments = new List<InlineDiffSegment>();

        var colonIndex = newLine.IndexOf(':');
        if (colonIndex > 0)
        {
            var keyPart = newLine.Substring(0, colonIndex + 1);
            segments.Add(new InlineDiffSegment(keyPart, ChangeType.Unchanged, 0, keyPart.Length));

            var valuePart = newLine.Substring(colonIndex + 1);
            var diffSegments = _diffRenderer.ComputeCharacterDiff(
                oldToken.ToString(),
                newToken.ToString());

            var offset = keyPart.Length;
            foreach (var seg in diffSegments)
            {
                segments.Add(new InlineDiffSegment(
                    seg.Text,
                    seg.ChangeType,
                    offset + seg.StartIndex,
                    offset + seg.EndIndex));
            }
        }
        else
        {
            return _diffRenderer.ComputeCharacterDiff(oldLine, newLine);
        }

        return segments;
    }
}
