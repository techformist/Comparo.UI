using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Comparo.UI.Common.Highlighting
{
    public enum TokenType
    {
        Key,
        String,
        Number,
        Boolean,
        Tag,
        Attribute,
        Content,
        None
    }

    public class HighlightToken
    {
        public TokenType TokenType { get; }
        public int StartIndex { get; }
        public int Length { get; }

        public HighlightToken(TokenType tokenType, int startIndex, int length)
        {
            TokenType = tokenType;
            StartIndex = startIndex;
            Length = length;
        }
    }

    public static class HighlightCache
    {
        private static readonly Dictionary<string, IEnumerable<HighlightToken>> _cache = new();
        private static readonly object _lock = new();

        public static bool TryGet(string key, out IEnumerable<HighlightToken>? tokens)
        {
            lock (_lock)
            {
                return _cache.TryGetValue(key, out tokens);
            }
        }

        public static void Set(string key, IEnumerable<HighlightToken> tokens)
        {
            lock (_lock)
            {
                _cache[key] = tokens;
            }
        }

        public static void Clear()
        {
            lock (_lock)
            {
                _cache.Clear();
            }
        }

        public static string GenerateKey(string content, string fileType)
        {
            return $"{fileType}_{content.GetHashCode()}";
        }
    }

    public class SyntaxHighlighter
    {
        private static readonly Regex JsonKeyRegex = new(@"""[^""]+""\s*:", RegexOptions.Compiled);
        private static readonly Regex JsonStringRegex = new(@"""[^""]*""", RegexOptions.Compiled);
        private static readonly Regex JsonNumberRegex = new(@"\b\d+\.?\d*\b", RegexOptions.Compiled);
        private static readonly Regex JsonBooleanRegex = new(@"\b(true|false|null)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex MarkdownHeaderRegex = new(@"^(#{1,6})\s.*$", RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly Regex MarkdownBoldRegex = new(@"\*\*[^*]+\*\*", RegexOptions.Compiled);
        private static readonly Regex MarkdownCodeBlockRegex = new(@"```[\s\S]*?```", RegexOptions.Compiled);
        private static readonly Regex MarkdownInlineCodeRegex = new(@"`[^`]+`", RegexOptions.Compiled);

        private static readonly Regex XmlTagRegex = new(@"<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex XmlAttributeRegex = new(@"\s[\w-]+=""[^""]*""", RegexOptions.Compiled);

        public static IEnumerable<HighlightToken> Highlight(string content, string fileType)
        {
            if (string.IsNullOrEmpty(content))
            {
                return Enumerable.Empty<HighlightToken>();
            }

            var cacheKey = HighlightCache.GenerateKey(content, fileType);
            if (HighlightCache.TryGet(cacheKey, out var cachedTokens) && cachedTokens != null)
            {
                return cachedTokens;
            }

            var tokens = fileType.ToLowerInvariant() switch
            {
                ".json" => HighlightJson(content),
                ".xml" => HighlightXml(content),
                ".md" or ".markdown" => HighlightMarkdown(content),
                _ => Enumerable.Empty<HighlightToken>()
            };

            HighlightCache.Set(cacheKey, tokens);
            return tokens;
        }

        private static IEnumerable<HighlightToken> HighlightJson(string content)
        {
            var tokens = new List<HighlightToken>();

            foreach (Match match in JsonKeyRegex.Matches(content))
            {
                var keyEnd = match.Value.IndexOf('"', 1);
                if (keyEnd > 0)
                {
                    tokens.Add(new HighlightToken(TokenType.Key, match.Index + 1, keyEnd - 1));
                }
            }

            foreach (Match match in JsonStringRegex.Matches(content))
            {
                var keyMatch = JsonKeyRegex.Match(content, Math.Max(0, match.Index - 20));
                if (!keyMatch.Success || keyMatch.Index + keyMatch.Length <= match.Index)
                {
                    tokens.Add(new HighlightToken(TokenType.String, match.Index + 1, match.Length - 2));
                }
            }

            foreach (Match match in JsonNumberRegex.Matches(content))
            {
                var stringMatch = JsonStringRegex.Match(content, match.Index);
                if (!stringMatch.Success || stringMatch.Index != match.Index)
                {
                    tokens.Add(new HighlightToken(TokenType.Number, match.Index, match.Length));
                }
            }

            foreach (Match match in JsonBooleanRegex.Matches(content))
            {
                var stringMatch = JsonStringRegex.Match(content, match.Index);
                if (!stringMatch.Success || stringMatch.Index != match.Index)
                {
                    tokens.Add(new HighlightToken(TokenType.Boolean, match.Index, match.Length));
                }
            }

            return tokens.OrderBy(t => t.StartIndex);
        }

        private static IEnumerable<HighlightToken> HighlightXml(string content)
        {
            var tokens = new List<HighlightToken>();

            foreach (Match match in XmlTagRegex.Matches(content))
            {
                var tagContent = match.Value;
                var tagNameStart = tagContent.StartsWith("</") ? 2 : 1;
                var tagNameEnd = tagContent.IndexOfAny(new[] { ' ', '/', '>' });
                
                if (tagNameEnd > tagNameStart)
                {
                    tokens.Add(new HighlightToken(TokenType.Tag, match.Index + tagNameStart, tagNameEnd - tagNameStart));
                }

                foreach (Match attrMatch in XmlAttributeRegex.Matches(tagContent))
                {
                    var attrNameEnd = attrMatch.Value.IndexOf('=');
                    if (attrNameEnd > 0)
                    {
                        var attrName = attrMatch.Value.TrimStart();
                        attrNameEnd = attrName.IndexOf('=');
                        if (attrNameEnd > 0)
                        {
                            tokens.Add(new HighlightToken(TokenType.Attribute, 
                                match.Index + attrMatch.Index, 
                                attrNameEnd));
                        }
                    }
                }
            }

            var lastTagEnd = 0;
            foreach (Match match in XmlTagRegex.Matches(content))
            {
                if (match.Index > lastTagEnd)
                {
                    tokens.Add(new HighlightToken(TokenType.Content, lastTagEnd, match.Index - lastTagEnd));
                }
                lastTagEnd = match.Index + match.Length;
            }

            if (lastTagEnd < content.Length)
            {
                tokens.Add(new HighlightToken(TokenType.Content, lastTagEnd, content.Length - lastTagEnd));
            }

            return tokens.Where(t => t.Length > 0).OrderBy(t => t.StartIndex);
        }

        private static IEnumerable<HighlightToken> HighlightMarkdown(string content)
        {
            var tokens = new List<HighlightToken>();

            foreach (Match match in MarkdownHeaderRegex.Matches(content))
            {
                var headerEnd = match.Value.IndexOf(' ');
                if (headerEnd > 0)
                {
                    tokens.Add(new HighlightToken(TokenType.Tag, match.Index, headerEnd));
                }
            }

            foreach (Match match in MarkdownCodeBlockRegex.Matches(content))
            {
                tokens.Add(new HighlightToken(TokenType.String, match.Index + 3, match.Length - 6));
            }

            foreach (Match match in MarkdownInlineCodeRegex.Matches(content))
            {
                tokens.Add(new HighlightToken(TokenType.String, match.Index + 1, match.Length - 2));
            }

            foreach (Match match in MarkdownBoldRegex.Matches(content))
            {
                tokens.Add(new HighlightToken(TokenType.Boolean, match.Index + 2, match.Length - 4));
            }

            return tokens.OrderBy(t => t.StartIndex);
        }
    }
}
