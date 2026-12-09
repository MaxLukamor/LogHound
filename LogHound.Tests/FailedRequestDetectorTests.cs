using System;
using System.Collections.Generic;
using LogHound.Core;
using Xunit;

namespace LogHound.Tests
{
    public class FailedRequestDetectorTests
    {
        private readonly FailedRequestDetector _detector = new();
        private readonly DateTimeOffset _baseTime = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public void Detect_ExactThresholdWithinWindow_ReturnsFinding()
        {
            var entries = new[]
            {
                CreateEntry("192.168.1.10", _baseTime, 401),
                CreateEntry("192.168.1.10", _baseTime.AddSeconds(10), 401),
                CreateEntry("192.168.1.10", _baseTime.AddSeconds(60), 401)
            };

            var findings = _detector.Detect(
                entries,
                codes: new HashSet<int> { 401 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            var finding = Assert.Single(findings);
            Assert.Equal("192.168.1.10", finding.Ip);
            Assert.Equal(3, finding.Count);
            Assert.Equal(_baseTime, finding.First);
            Assert.Equal(_baseTime.AddSeconds(60), finding.Last);
        }

        [Fact]
        public void Detect_OneLessThanThreshold_ReturnsEmpty()
        {
            var entries = new[]
            {
                CreateEntry("192.168.1.10", _baseTime, 401),
                CreateEntry("192.168.1.10", _baseTime.AddSeconds(5), 401)
            };

            var findings = _detector.Detect(
                entries,
                codes: new HashSet<int> { 401 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            Assert.Empty(findings);
        }

        [Fact]
        public void Detect_EntriesSpreadWiderThanWindow_ReturnsEmpty()
        {
            var entries = new[]
            {
                CreateEntry("192.168.1.10", _baseTime, 401),
                CreateEntry("192.168.1.10", _baseTime.AddSeconds(31), 401),
                CreateEntry("192.168.1.10", _baseTime.AddSeconds(62), 401)
            };

            var findings = _detector.Detect(
                entries,
                codes: new HashSet<int> { 401 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            Assert.Empty(findings);
        }

        [Fact]
        public void Detect_TwoIpsOnlyOneExceedsThreshold_ReturnsFindingOnlyForAttacker()
        {
            var entries = new[]
            {
                CreateEntry("10.0.0.1", _baseTime, 401),
                CreateEntry("10.0.0.1", _baseTime.AddSeconds(10), 401),
                CreateEntry("10.0.0.99", _baseTime.AddSeconds(5), 401),
                CreateEntry("10.0.0.99", _baseTime.AddSeconds(15), 401),
                CreateEntry("10.0.0.99", _baseTime.AddSeconds(25), 401)
            };

            var findings = _detector.Detect(
                entries,
                codes: new HashSet<int> { 401 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            var finding = Assert.Single(findings);
            Assert.Equal("10.0.0.99", finding.Ip);
            Assert.Equal(3, finding.Count);
        }

        [Fact]
        public void Detect_UnorderedEntries_SortsAndDetectsFindingCorrectly()
        {
            var entries = new[]
            {
                CreateEntry("192.168.1.50", _baseTime.AddSeconds(40), 403),
                CreateEntry("192.168.1.50", _baseTime, 403),
                CreateEntry("192.168.1.50", _baseTime.AddSeconds(20), 403)
            };

            var findings = _detector.Detect(
                entries,
                codes: new HashSet<int> { 403 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            var finding = Assert.Single(findings);
            Assert.Equal("192.168.1.50", finding.Ip);
            Assert.Equal(3, finding.Count);
            Assert.Equal(_baseTime, finding.First);
            Assert.Equal(_baseTime.AddSeconds(40), finding.Last);
        }

        [Fact]
        public void Detect_StatusCodeFiltering_CountsOnlySpecifiedCodes()
        {
            var entries = new[]
            {
                CreateEntry("192.168.1.77", _baseTime, 401),
                CreateEntry("192.168.1.77", _baseTime.AddSeconds(10), 403),
                CreateEntry("192.168.1.77", _baseTime.AddSeconds(20), 401),
                CreateEntry("192.168.1.77", _baseTime.AddSeconds(30), 404)
            };

            var findingsBoth = _detector.Detect(
                entries,
                codes: new HashSet<int> { 401, 403 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            var finding = Assert.Single(findingsBoth);
            Assert.Equal(3, finding.Count);

            var findingsOnly401 = _detector.Detect(
                entries,
                codes: new HashSet<int> { 401 },
                threshold: 3,
                window: TimeSpan.FromMinutes(1));

            Assert.Empty(findingsOnly401);
        }

        [Fact]
        public void Detect_InvalidArgumentsOrEmptyCodes_BehavesAsExpected()
        {
            var entries = new[] { CreateEntry("192.168.1.1", _baseTime, 401) };

            var emptyResult = _detector.Detect(entries, new HashSet<int>(), 1, TimeSpan.FromMinutes(1));
            Assert.Empty(emptyResult);

            Assert.Throws<ArgumentNullException>(() =>
                _detector.Detect(null!, new HashSet<int> { 401 }, 1, TimeSpan.FromMinutes(1)));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _detector.Detect(entries, new HashSet<int> { 401 }, 0, TimeSpan.FromMinutes(1)));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                _detector.Detect(entries, new HashSet<int> { 401 }, 1, TimeSpan.FromSeconds(-1)));
        }

        private static LogEntry CreateEntry(string ip, DateTimeOffset time, int status)
        {
            return new LogEntry
            {
                Ip = ip,
                Time = time,
                Status = status
            };
        }
    }
}
