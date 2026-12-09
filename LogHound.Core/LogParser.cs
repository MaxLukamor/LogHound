using System;
using System.Globalization;
using System.Net;

namespace LogHound.Core
{
    public static class LogParser
    {
        private const string DateFormat = "dd/MMM/yyyy:HH:mm:ss zzz";

        public static bool TryParse(string? line, out LogEntry entry)
        {
            entry = default!;
          
            if (string.IsNullOrWhiteSpace(line))
            {
                return false;
            }

            ReadOnlySpan<char> span = line.AsSpan().Trim();
          
            int firstSpace = span.IndexOf(' ');
            if (firstSpace <= 0)
            {
                return false;
            }

            ReadOnlySpan<char> ipSpan = span.Slice(0, firstSpace);
            if (!IPAddress.TryParse(ipSpan, out _))
            {
                return false;
            }

            int openBracket = span.IndexOf('[');
            int closeBracket = span.IndexOf(']');
            if (openBracket <= firstSpace || closeBracket <= openBracket)
            {
                return false;
            }

            ReadOnlySpan<char> identAndUser = span.Slice(firstSpace, openBracket - firstSpace).Trim();
            if (!identAndUser.SequenceEqual("- -".AsSpan()))
            {
                return false;
            }

            ReadOnlySpan<char> dateSpan = span.Slice(openBracket + 1, closeBracket - openBracket - 1);
            if (!DateTimeOffset.TryParseExact(
                    dateSpan,
                    DateFormat.AsSpan(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTimeOffset time))
            {
                return false;
            }

            ReadOnlySpan<char> afterDate = span.Slice(closeBracket + 1).TrimStart();
            if (afterDate.IsEmpty || afterDate[0] != '"')
            {
                return false;
            }

            ReadOnlySpan<char> insideQuotesAndRest = afterDate.Slice(1);
            int closeQuote = insideQuotesAndRest.IndexOf('"');
            if (closeQuote <= 0)
            {
                return false;
            }

            ReadOnlySpan<char> requestSpan = insideQuotesAndRest.Slice(0, closeQuote);
            int methodEnd = requestSpan.IndexOf(' ');
            if (methodEnd <= 0)
            {
                return false;
            }

            ReadOnlySpan<char> methodSpan = requestSpan.Slice(0, methodEnd);
            ReadOnlySpan<char> pathAndProto = requestSpan.Slice(methodEnd + 1).TrimStart();
            int pathEnd = pathAndProto.IndexOf(' ');
            if (pathEnd <= 0)
            {
                return false;
            }

            ReadOnlySpan<char> pathSpan = pathAndProto.Slice(0, pathEnd);
            ReadOnlySpan<char> protoSpan = pathAndProto.Slice(pathEnd + 1).Trim();
            if (protoSpan.IsEmpty)
            {
                return false;
            }

            ReadOnlySpan<char> statusAndSize = insideQuotesAndRest.Slice(closeQuote + 1).TrimStart();
            int statusEnd = statusAndSize.IndexOf(' ');
            if (statusEnd <= 0)
            {
                return false;
            }

            ReadOnlySpan<char> statusSpan = statusAndSize.Slice(0, statusEnd);
            if (!int.TryParse(statusSpan, NumberStyles.None, CultureInfo.InvariantCulture, out int status) ||
                status < 100 || status > 599)
            {
                return false;
            }

            ReadOnlySpan<char> sizeSpan = statusAndSize.Slice(statusEnd + 1).Trim();
            if (sizeSpan.IsEmpty || sizeSpan.IndexOf(' ') != -1)
            {
                return false;
            }

            if (!sizeSpan.SequenceEqual("-".AsSpan()) &&
                !long.TryParse(sizeSpan, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                return false;
            }

            entry = new LogEntry
            {
                Ip = ipSpan.ToString(),
                Time = time,
                Method = methodSpan.ToString(),
                Path = pathSpan.ToString(),
                Status = status
            };

            return true;
        }
    }
}
