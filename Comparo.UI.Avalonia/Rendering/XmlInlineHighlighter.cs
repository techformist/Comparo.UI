using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using AngleSharp.Dom;
using Comparo.Core.DiffModels;

namespace Comparo.UI.Common.Rendering;

public class XmlInlineHighlighter
{
    private readonly InlineDiffRenderer _diffRenderer;

    public XmlInlineHighlighter(InlineDiffRenderer diffRenderer)
    {
        _diffRenderer = diffRenderer;
    }

    public List<InlineDiffSegment> HighlightXmlChanges(string oldLine, string newLine)
    {
        var segments = new List<InlineDiffSegment>();

        if (string.IsNullOrWhiteSpace(oldLine) && string.IsNullOrWhiteSpace(newLine))
        {
            return segments;
        }

        var oldAttrChanges = ExtractAttributeChanges(oldLine);
        var newAttrChanges = ExtractAttributeChanges(newLine);

        if (oldAttrChanges.Count > 0 || newAttrChanges.Count > 0)
        {
            return HighlightXmlAttributeDifferences(oldAttrChanges, newAttrChanges, oldLine, newLine);
        }

        return _diffRenderer.ComputeCharacterDiff(oldLine, newLine);
    }

    private Dictionary<string, string> ExtractAttributeChanges(string line)
    {
        var attributes = new Dictionary<string, string>();
        var attrRegex = new Regex(@"(\w+)=""([^""]*)""");
        var matches = attrRegex.Matches(line);

        foreach (Match match in matches)
        {
            attributes[match.Groups[1].Value] = match.Groups[2].Value;
        }

        return attributes;
    }

    private List<InlineDiffSegment> HighlightXmlAttributeDifferences(
        Dictionary<string, string> oldAttrs,
        Dictionary<string, string> newAttrs,
        string oldLine,
        string newLine)
    {
        var segments = new List<InlineDiffSegment>();

        var allAttrNames = new HashSet<string>(oldAttrs.Keys);
        allAttrNames.UnionWith(newAttrs.Keys);

        var currentPos = 0;

        foreach (var attrName in allAttrNames.OrderBy(x => x))
        {
            var oldHasAttr = oldAttrs.TryGetValue(attrName, out var oldValue);
            var newHasAttr = newAttrs.TryGetValue(attrName, out var newValue);

            var attrPattern = $@"{Regex.Escape(attrName)}=""[^""]*""";
            var match = Regex.Match(newLine.Substring(currentPos), attrPattern);

            if (!match.Success)
            {
                continue;
            }

            var attrStart = currentPos + match.Index;
            var attrEnd = currentPos + match.Index + match.Length;
            var nameEnd = currentPos + match.Index + attrName.Length + 1;

            segments.Add(new InlineDiffSegment(
                newLine.Substring(attrStart, attrName.Length + 1),
                ChangeType.Unchanged,
                attrStart,
                nameEnd));

            if (oldHasAttr && newHasAttr && oldValue != newValue)
            {
                var valueDiff = _diffRenderer.ComputeCharacterDiff(oldValue ?? "", newValue ?? "");
                var valueStart = nameEnd;
                foreach (var valSeg in valueDiff)
                {
                    segments.Add(new InlineDiffSegment(
                        valSeg.Text,
                        valSeg.ChangeType,
                        valueStart + valSeg.StartIndex,
                        valueStart + valSeg.EndIndex));
                }
            }
            else if (!oldHasAttr && newHasAttr)
            {
                segments.Add(new InlineDiffSegment(
                    newLine.Substring(nameEnd, attrEnd - nameEnd),
                    ChangeType.Added,
                    nameEnd,
                    attrEnd));
            }
            else if (oldHasAttr && !newHasAttr)
            {
                segments.Add(new InlineDiffSegment(
                    newLine.Substring(nameEnd, attrEnd - nameEnd),
                    ChangeType.Deleted,
                    nameEnd,
                    attrEnd));
            }
            else
            {
                segments.Add(new InlineDiffSegment(
                    newLine.Substring(nameEnd, attrEnd - nameEnd),
                    ChangeType.Unchanged,
                    nameEnd,
                    attrEnd));
            }

            currentPos = attrEnd;
        }

        if (segments.Count == 0)
        {
            return _diffRenderer.ComputeCharacterDiff(oldLine, newLine);
        }

        return segments;
    }
}
