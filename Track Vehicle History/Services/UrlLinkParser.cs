using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Track_Vehicle_History.Services
{
    /// <summary>
    /// Represents a contiguous text segment produced by <see cref="UrlLinkParser.Tokenize"/>,
    /// either plain text or a validated HTTP/HTTPS hyperlink.
    /// </summary>
    /// <param name="Text">The exact display text extracted from the source string.</param>
    /// <param name="Uri">The validated absolute HTTP/HTTPS <see cref="System.Uri"/> if this segment is a link; otherwise <c>null</c>.</param>
    public sealed record TextSegment(string Text, Uri? Uri)
    {
        /// <summary>Gets a value indicating whether this segment represents a clickable web link.</summary>
        public bool IsLink => Uri is not null;
    }

    /// <summary>
    /// Detects and normalizes embedded web URLs (<c>https://</c>, <c>http://</c>, and <c>www.</c>)
    /// inside freeform notes while stripping trailing sentence punctuation and preserving balanced parentheses.
    /// </summary>
    public static partial class UrlLinkParser
    {
        // Matches explicit http(s):// URLs or standalone www. domains delimited by whitespace or quotes/brackets.
        [GeneratedRegex(@"(?:https?://|(?<![A-Za-z0-9._-])www\.)[^\s<>""'`]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex UrlPattern();

        /// <summary>
        /// Splits <paramref name="input"/> into ordered plain-text and clickable-link segments so callers
        /// can render inline hyperlinks in XAML or PDF documents without losing surrounding text.
        /// </summary>
        /// <param name="input">The raw notes text to inspect.</param>
        /// <returns>An ordered list of <see cref="TextSegment"/> entries covering the entire input string.</returns>
        public static List<TextSegment> Tokenize(string? input)
        {
            var segments = new List<TextSegment>();
            if (string.IsNullOrEmpty(input))
            {
                return segments;
            }

            int cursor = 0;
            foreach (Match match in UrlPattern().Matches(input))
            {
                string raw = match.Value;
                string trimmed = TrimTrailingPunctuation(raw);

                if (TryBuildWebUri(trimmed, out Uri? uri))
                {
                    if (match.Index > cursor)
                    {
                        segments.Add(new TextSegment(input[cursor..match.Index], null));
                    }

                    segments.Add(new TextSegment(trimmed, uri));
                    cursor = match.Index + trimmed.Length;
                }
            }

            if (cursor < input.Length)
            {
                segments.Add(new TextSegment(input[cursor..], null));
            }

            return segments;
        }

        /// <summary>
        /// Extracts distinct validated web URLs found in <paramref name="input"/>, preserving first-seen order.
        /// </summary>
        /// <param name="input">The notes text to scan.</param>
        /// <returns>Distinct <see cref="TextSegment"/> link items.</returns>
        public static List<TextSegment> ExtractLinks(string? input)
        {
            var links = new List<TextSegment>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (TextSegment segment in Tokenize(input))
            {
                if (segment.Uri is not null && seen.Add(segment.Uri.AbsoluteUri))
                {
                    links.Add(segment);
                }
            }

            return links;
        }

        /// <summary>
        /// Trims trailing prose punctuation (periods, commas, quotes, and unmatched closing brackets)
        /// from a matched URL candidate while keeping balanced parentheses such as Wikipedia links intact.
        /// </summary>
        private static string TrimTrailingPunctuation(string candidate)
        {
            int end = candidate.Length;
            while (end > 0)
            {
                char last = candidate[end - 1];
                if (last is '.' or ',' or ';' or ':' or '!' or '?' or '\'' or '"')
                {
                    end--;
                    continue;
                }

                if (last == ')' && CountChar(candidate, end, ')') > CountChar(candidate, end, '('))
                {
                    end--;
                    continue;
                }

                if (last == ']' && CountChar(candidate, end, ']') > CountChar(candidate, end, '['))
                {
                    end--;
                    continue;
                }

                if (last == '}' && CountChar(candidate, end, '}') > CountChar(candidate, end, '{'))
                {
                    end--;
                    continue;
                }

                break;
            }

            return candidate[..end];
        }

        /// <summary>Counts occurrences of <paramref name="target"/> in the prefix <c>text[..length]</c>.</summary>
        private static int CountChar(string text, int length, char target)
        {
            int count = 0;
            for (int i = 0; i < length; i++)
            {
                if (text[i] == target)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Validates and normalizes a URL string into an absolute HTTP or HTTPS <see cref="Uri"/>.
        /// Rejects non-web schemes so arbitrary local commands or file URIs are never launched.
        /// </summary>
        private static bool TryBuildWebUri(string candidate, out Uri? uri)
        {
            uri = null;
            if (string.IsNullOrWhiteSpace(candidate))
            {
                return false;
            }

            string normalized = candidate.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
                ? $"https://{candidate}"
                : candidate;

            if (Uri.TryCreate(normalized, UriKind.Absolute, out Uri? parsed) &&
                (parsed.Scheme == Uri.UriSchemeHttp || parsed.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrWhiteSpace(parsed.Host) &&
                parsed.Host.Contains('.'))
            {
                uri = parsed;
                return true;
            }

            return false;
        }
    }
}

