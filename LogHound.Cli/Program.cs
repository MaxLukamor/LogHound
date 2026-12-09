using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using LogHound.Core;

namespace LogHound.Cli
{
    internal class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]) || args[0].StartsWith("--"))
            {
                Console.Error.WriteLine("Ошибка: не указан путь к файлу логов.");
                PrintUsage();
                return 1;
            }

            string filePath = args[0];

            if (!File.Exists(filePath))
            {
                Console.Error.WriteLine($"Ошибка: файл не найден по пути '{filePath}'.");
                return 2;
            }

            if (!TryParseOptions(args.Skip(1).ToArray(), out var options, out string? errorMessage))
            {
                Console.Error.WriteLine($"Ошибка параметров: {errorMessage}");
                PrintUsage();
                return 1;
            }

            long totalLines = 0;
            long parsedLines = 0;
            long failedLines = 0;
            var entries = new List<LogEntry>();

            try
            {
                foreach (string line in File.ReadLines(filePath))
                {
                    totalLines++;

                    if (LogParser.TryParse(line, out LogEntry entry))
                    {
                        parsedLines++;
                        entries.Add(entry);
                    }
                    else
                    {
                        failedLines++;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Ошибка при чтении файла: {ex.Message}");
                return 3;
            }

            Console.WriteLine($"Всего строк: {totalLines}");
            Console.WriteLine($"Разобрано: {parsedLines}");
            Console.WriteLine($"Не разобрано: {failedLines}");
            Console.WriteLine();

            var detector = new FailedRequestDetector();
            IReadOnlyList<Finding> findings = detector.Detect(
                entries,
                options.Codes,
                options.Threshold,
                TimeSpan.FromSeconds(options.WindowSeconds));

            if (findings.Count == 0)
            {
                Console.WriteLine("Подозрительная активность не обнаружена.");
            }
            else
            {
                Console.WriteLine($"Обнаружено подозрительных IP: {findings.Count}");
                foreach (Finding finding in findings)
                {
                    Console.WriteLine(
                        $"- {finding.Ip}: {finding.Count} запросов с {finding.First:dd/MMM/yyyy:HH:mm:ss zzz} по {finding.Last:dd/MMM/yyyy:HH:mm:ss zzz}");
                }
            }

            return 0;
        }

        private static bool TryParseOptions(string[] optionArgs, out CliOptions options, out string? error)
        {
            options = new CliOptions();
            error = null;

            for (int i = 0; i < optionArgs.Length; i++)
            {
                string flag = optionArgs[i];

                if (i + 1 >= optionArgs.Length)
                {
                    error = $"для параметра '{flag}' не указано значение.";
                    return false;
                }

                string value = optionArgs[++i];

                switch (flag)
                {
                    case "--codes":
                        var parsedCodes = new HashSet<int>();
                        string[] parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                        if (parts.Length == 0)
                        {
                            error = "список кодов ответа (--codes) не может быть пустым.";
                            return false;
                        }

                        foreach (string part in parts)
                        {
                            if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int code))
                            {
                                error = $"код ответа '{part}' не является целым числом.";
                                return false;
                            }
                            parsedCodes.Add(code);
                        }

                        options.Codes = parsedCodes;
                        break;

                    case "--threshold":
                        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int threshold))
                        {
                            error = $"значение --threshold ('{value}') не является целым числом.";
                            return false;
                        }

                        if (threshold < 1)
                        {
                            error = "значение --threshold должно быть не меньше 1.";
                            return false;
                        }

                        options.Threshold = threshold;
                        break;

                    case "--window":
                        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int windowSeconds))
                        {
                            error = $"значение --window ('{value}') не является целым числом.";
                            return false;
                        }

                        if (windowSeconds < 0)
                        {
                            error = "значение --window не может быть отрицательным.";
                            return false;
                        }

                        options.WindowSeconds = windowSeconds;
                        break;

                    default:
                        error = $"неизвестный параметр '{flag}'.";
                        return false;
                }
            }

            return true;
        }

        private static void PrintUsage()
        {
            Console.Error.WriteLine("Использование: LogHound.Cli <путь_к_файлу> [--codes 401,403] [--threshold 5] [--window 60]");
        }

        private sealed class CliOptions
        {
            public HashSet<int> Codes { get; set; } = new() { 401 };
            public int Threshold { get; set; } = 5;
            public int WindowSeconds { get; set; } = 60;
        }
    }
}
