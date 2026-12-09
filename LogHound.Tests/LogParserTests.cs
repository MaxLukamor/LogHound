using System;
using LogHound.Core;
using Xunit;

namespace LogHound.Tests
{
    public class LogParserTests
    {
        [Fact]
        public void TryParse_ValidLogLine_ReturnsTrueAndPopulatesLogEntry()
        {
            string line = @"192.168.1.45 - - [01/Dec/2026:10:15:32 +0300] ""GET /api/v1/users?active=true HTTP/1.1"" 200 1024";
            var expectedTime = new DateTimeOffset(2026, 12, 1, 10, 15, 32, TimeSpan.FromHours(3));

            bool result = LogParser.TryParse(line, out LogEntry entry);

            Assert.True(result);
            Assert.NotNull(entry);
            Assert.Equal("192.168.1.45", entry.Ip);
            Assert.Equal(expectedTime, entry.Time);
            Assert.Equal("GET", entry.Method);
            Assert.Equal("/api/v1/users?active=true", entry.Path);
            Assert.Equal(200, entry.Status);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("\t\r\n")]
        [InlineData(null)]
        public void TryParse_EmptyOrWhitespaceLine_ReturnsFalse(string? line)
        {
            bool result = LogParser.TryParse(line!, out LogEntry entry);
            Assert.False(result);
            Assert.Null(entry);
        }

        [Theory]
        [InlineData("Просто произвольный текст, не имеющий отношения к логам")]
        [InlineData("2026-12-01 10:15:32 [INFO] Application started successfully")]
        [InlineData("not-an-ip - - [01/Dec/2026:10:15:32 +0300] \"GET / HTTP/1.1\" 200 512")]
        public void TryParse_ArbitraryNonLogText_ReturnsFalse(string line)
        {
            bool result = LogParser.TryParse(line, out LogEntry entry);

            Assert.False(result);
            Assert.Null(entry);
        }

        [Theory]
        [InlineData("192.168.1.45 - -")]
        [InlineData("192.168.1.45 - - [01/Dec/2026:10:15:32")]
        [InlineData("192.168.1.45 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html")]
        [InlineData("192.168.1.45 - - [01/Dec/2026:10:15:32 +0300] \"GET /index.html HTTP/1.1\" 200")]
        public void TryParse_TruncatedLine_ReturnsFalse(string line)
        {
            bool result = LogParser.TryParse(line, out LogEntry entry);

            Assert.False(result);
            Assert.Null(entry);
        }
    }
}
