using System;
using System.Collections.Generic;
using System.Linq;

namespace LogHound.Core
{
    public class FailedRequestDetector
    {
        public IReadOnlyList<Finding> Detect(
            IEnumerable<LogEntry> entries,
            ISet<int> codes,
            int threshold,
            TimeSpan window)
        {
            if (entries is null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            if (codes is null)
            {
                throw new ArgumentNullException(nameof(codes));
            }

            if (threshold < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(threshold),
                    threshold,
                    "Пороговое значение должно быть не меньше 1.");
            }

            if (window < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(window),
                    window,
                    "Временное окно не может быть отрицательным.");
            }

            if (codes.Count == 0)
            {
                return Array.Empty<Finding>();
            }

            var findings = new List<Finding>();

            var groupedByIp = entries
                .Where(e => e is not null && codes.Contains(e.Status))
                .GroupBy(e => e.Ip);

            foreach (var group in groupedByIp)
            {
                List<LogEntry> sortedEntries = group
                    .OrderBy(e => e.Time)
                    .ToList();

                if (sortedEntries.Count < threshold)
                {
                    continue;
                }

                int left = 0;
                Finding? bestFinding = null;

                for (int right = 0; right < sortedEntries.Count; right++)
                {
                    while (sortedEntries[right].Time - sortedEntries[left].Time > window)
                    {
                        left++;
                    }

                    int currentCount = right - left + 1;

                    if (currentCount >= threshold && (bestFinding is null || currentCount > bestFinding.Count))
                    {
                        bestFinding = new Finding
                        {
                            Ip = group.Key,
                            Count = currentCount,
                            First = sortedEntries[left].Time,
                            Last = sortedEntries[right].Time
                        };
                    }
                }

                if (bestFinding is not null)
                {
                    findings.Add(bestFinding);
                }
            }

            return findings;
        }
    }
}
