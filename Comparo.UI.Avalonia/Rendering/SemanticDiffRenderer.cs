using System;
using System.Collections.Generic;
using System.Linq;
using Comparo.Core.DiffModels;
using Newtonsoft.Json.Linq;
using AngleSharp;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Comparo.UI.Common.Rendering;

public class SemanticDiffRenderer
{
    private readonly LineRenderCache<string, Dictionary<string, int[]>> _jsonLineCache;
    private readonly LineRenderCache<string, Dictionary<string, int[]>> _xmlLineCache;

    public SemanticDiffRenderer()
    {
        _jsonLineCache = new LineRenderCache<string, Dictionary<string, int[]>>(100);
        _xmlLineCache = new LineRenderCache<string, Dictionary<string, int[]>>(100);
    }

    public SideBySideModel RenderJsonDiff(JsonPathChange[] changes, string leftContent, string rightContent)
    {
        var model = new SideBySideModel();
        var leftLines = leftContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var rightLines = rightContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        var leftLineMap = GetJsonLineMap(leftContent);
        var rightLineMap = GetJsonLineMap(rightContent);

        var leftChangedLines = new HashSet<int>();
        var rightChangedLines = new HashSet<int>();

        foreach (var change in changes)
        {
            var changeType = MapJsonOperationToChangeType(change);
            var lineNumbers = GetLineNumbersForJsonPath(change.Path, leftLineMap, rightLineMap);

            foreach (var lineNum in lineNumbers.leftLines)
            {
                leftChangedLines.Add(lineNum);
            }

            foreach (var lineNum in lineNumbers.rightLines)
            {
                rightChangedLines.Add(lineNum);
            }
        }

        var maxLines = Math.Max(leftLines.Length, rightLines.Length);

        for (int i = 0; i < maxLines; i++)
        {
            int? leftLineNum = i < leftLines.Length ? i + 1 : null;
            int? rightLineNum = i < rightLines.Length ? i + 1 : null;
            string leftLineContent = i < leftLines.Length ? leftLines[i] : string.Empty;
            string rightLineContent = i < rightLines.Length ? rightLines[i] : string.Empty;

            ChangeType lineChangeType = ChangeType.Unchanged;
            string? semanticPath = null;

            if (leftChangedLines.Contains(i) && rightChangedLines.Contains(i))
            {
                lineChangeType = ChangeType.Modified;
            }
            else if (leftChangedLines.Contains(i))
            {
                lineChangeType = ChangeType.Deleted;
            }
            else if (rightChangedLines.Contains(i))
            {
                lineChangeType = ChangeType.Added;
            }

            var change = changes.FirstOrDefault(c => GetLineNumbersForJsonPath(c.Path, leftLineMap, rightLineMap)
                .leftLines.Contains(i) || GetLineNumbersForJsonPath(c.Path, leftLineMap, rightLineMap).rightLines.Contains(i));
            
            if (change != null)
            {
                semanticPath = change.Path;
            }

            var line = new SideBySideDiffLine(leftLineNum, rightLineNum, leftLineContent, rightLineContent, lineChangeType, semanticPath);
            model.AddLine(line);
        }

        return model;
    }

    public SideBySideModel RenderXmlDiff(XPathChange[] changes, string leftContent, string rightContent)
    {
        var model = new SideBySideModel();
        var leftLines = leftContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);
        var rightLines = rightContent.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

        var leftLineMap = GetXmlLineMap(leftContent);
        var rightLineMap = GetXmlLineMap(rightContent);

        var leftChangedLines = new HashSet<int>();
        var rightChangedLines = new HashSet<int>();

        foreach (var change in changes)
        {
            var changeType = MapXPathChangeToChangeType(change);
            var lineNumbers = GetLineNumbersForXPath(change.XPath, leftLineMap, rightLineMap);

            foreach (var lineNum in lineNumbers.leftLines)
            {
                leftChangedLines.Add(lineNum);
            }

            foreach (var lineNum in lineNumbers.rightLines)
            {
                rightChangedLines.Add(lineNum);
            }
        }

        var maxLines = Math.Max(leftLines.Length, rightLines.Length);

        for (int i = 0; i < maxLines; i++)
        {
            int? leftLineNum = i < leftLines.Length ? i + 1 : null;
            int? rightLineNum = i < rightLines.Length ? i + 1 : null;
            string leftLineContent = i < leftLines.Length ? leftLines[i] : string.Empty;
            string rightLineContent = i < rightLines.Length ? rightLines[i] : string.Empty;

            ChangeType lineChangeType = ChangeType.Unchanged;
            string? semanticPath = null;

            if (leftChangedLines.Contains(i) && rightChangedLines.Contains(i))
            {
                lineChangeType = ChangeType.Modified;
            }
            else if (leftChangedLines.Contains(i))
            {
                lineChangeType = ChangeType.Deleted;
            }
            else if (rightChangedLines.Contains(i))
            {
                lineChangeType = ChangeType.Added;
            }

            var change = changes.FirstOrDefault(c => GetLineNumbersForXPath(c.XPath, leftLineMap, rightLineMap)
                .leftLines.Contains(i) || GetLineNumbersForXPath(c.XPath, leftLineMap, rightLineMap).rightLines.Contains(i));
            
            if (change != null)
            {
                semanticPath = change.XPath;
            }

            var line = new SideBySideDiffLine(leftLineNum, rightLineNum, leftLineContent, rightLineContent, lineChangeType, semanticPath);
            model.AddLine(line);
        }

        return model;
    }

    private Dictionary<string, int[]> GetJsonLineMap(string content)
    {
        return _jsonLineCache.GetOrAdd(content, _ =>
        {
            var settings = new JsonLoadSettings
            {
                CommentHandling = CommentHandling.Ignore,
                LineInfoHandling = LineInfoHandling.Load
            };
            var token = JToken.Parse(content, settings);

            var lineMap = new Dictionary<string, List<int>>();
            BuildJsonLineMap(token, lineMap);

            return lineMap.ToDictionary(x => x.Key, x => x.Value.ToArray());
        });
    }

    private void BuildJsonLineMap(JToken token, Dictionary<string, List<int>> lineMap, string currentPath = "")
    {
        var lineNumber = GetJsonLineNumber(token);
        if (lineNumber.HasValue)
        {
            var line = lineNumber.Value - 1;
            if (!lineMap.ContainsKey(currentPath))
            {
                lineMap[currentPath] = new List<int> { line };
            }
            else
            {
                lineMap[currentPath].Add(line);
            }
        }

        switch (token)
        {
            case JObject obj:
                foreach (var property in obj.Properties())
                {
                    var propertyPath = string.IsNullOrEmpty(currentPath)
                        ? $"$.{property.Name}"
                        : $"{currentPath}.{property.Name}";
                    BuildJsonLineMap(property.Value, lineMap, propertyPath);
                }
                break;

            case JArray array:
                for (int i = 0; i < array.Count; i++)
                {
                    var elementPath = $"{currentPath}[{i}]";
                    BuildJsonLineMap(array[i], lineMap, elementPath);
                }
                break;
        }
    }

    private int? GetJsonLineNumber(JToken token)
    {
        // IJsonLineInfo is internal in Newtonsoft.Json, cannot be used directly
        // For now, return null to indicate we can't determine the line number
        // A future enhancement would be to parse the JSON string to determine line positions
        return null;
    }

    private Dictionary<string, int[]> GetXmlLineMap(string content)
    {
        return _xmlLineCache.GetOrAdd(content, _ =>
        {
            var parser = new AngleSharp.Html.Parser.HtmlParser();
            var document = parser.ParseDocument(content);

            var lineMap = new Dictionary<string, int[]>();

            BuildXmlLineMap(document.DocumentElement, lineMap, "");

            return lineMap;
        });
    }

    private void BuildXmlLineMap(INode node, Dictionary<string, int[]> lineMap, string currentPath)
    {
        if (node is IElement element)
        {
            var xpath = BuildXPath(element, currentPath);
            if (!string.IsNullOrEmpty(xpath))
            {
                if (!lineMap.ContainsKey(xpath))
                {
                    lineMap[xpath] = Array.Empty<int>();
                }
            }

            foreach (var child in element.ChildNodes)
            {
                BuildXmlLineMap(child, lineMap, xpath);
            }
        }
    }

    private string BuildXPath(IElement element, string parentPath)
    {
        var tagName = element.TagName;
        var siblings = element.ParentElement?.ChildNodes.Where(e => e is IElement elem && elem.TagName == tagName).ToList();
        int index = 1;

        if (siblings != null && siblings.Count > 1)
        {
            index = siblings.IndexOf(element) + 1;
            return string.IsNullOrEmpty(parentPath)
                ? $"/{tagName}[{index}]"
                : $"{parentPath}/{tagName}[{index}]";
        }

        return string.IsNullOrEmpty(parentPath)
            ? $"/{tagName}"
            : $"{parentPath}/{tagName}";
    }

    private (int[] leftLines, int[] rightLines) GetLineNumbersForJsonPath(
        string path,
        Dictionary<string, int[]> leftLineMap,
        Dictionary<string, int[]> rightLineMap)
    {
        leftLineMap.TryGetValue(path, out var leftLines);
        rightLineMap.TryGetValue(path, out var rightLines);

        return (leftLines ?? Array.Empty<int>(), rightLines ?? Array.Empty<int>());
    }

    private (int[] leftLines, int[] rightLines) GetLineNumbersForXPath(
        string xpath,
        Dictionary<string, int[]> leftLineMap,
        Dictionary<string, int[]> rightLineMap)
    {
        leftLineMap.TryGetValue(xpath, out var leftLines);
        rightLineMap.TryGetValue(xpath, out var rightLines);

        return (leftLines ?? Array.Empty<int>(), rightLines ?? Array.Empty<int>());
    }

    private ChangeType MapJsonOperationToChangeType(JsonPathChange change)
    {
        return change.Operation switch
        {
            JsonPathOperation.Add => ChangeType.Added,
            JsonPathOperation.Remove => ChangeType.Deleted,
            JsonPathOperation.Replace => ChangeType.Modified,
            JsonPathOperation.Move => ChangeType.Reordered,
            JsonPathOperation.Copy => ChangeType.Added,
            _ => ChangeType.Unchanged
        };
    }

    private ChangeType MapXPathChangeToChangeType(XPathChange change)
    {
        return change.ChangeType switch
        {
            XPathChangeType.AddElement => ChangeType.Added,
            XPathChangeType.RemoveElement => ChangeType.Deleted,
            XPathChangeType.ModifyElement => ChangeType.Modified,
            XPathChangeType.ModifyAttribute => ChangeType.Modified,
            XPathChangeType.AddAttribute => ChangeType.Added,
            XPathChangeType.RemoveAttribute => ChangeType.Deleted,
            XPathChangeType.ReorderElement => ChangeType.Reordered,
            _ => ChangeType.Unchanged
        };
    }
}
