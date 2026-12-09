using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace LogHound.Generator
{
    internal class Program
    {
        private const string LogDateFormat = "dd/MMM/yyyy:HH:mm:ss zzz";

        private static readonly string[] IpPool =
        {
            "192.168.1.10", "192.168.1.11", "192.168.1.15", "192.168.1.24", "192.168.1.33",
            "192.168.1.42", "192.168.1.55", "192.168.1.67", "192.168.1.78", "192.168.1.89",
            "10.0.0.5", "10.0.0.12", "10.0.0.19", "10.0.0.27", "10.0.0.34",
            "10.0.0.48", "10.0.0.51", "10.0.0.63", "10.0.0.77", "10.0.0.91",
            "172.16.0.14", "172.16.0.29", "172.16.0.44", "172.16.0.82", "172.16.0.105"
        };

        private static readonly string[] Methods = { "GET", "GET", "GET", "POST", "PUT", "DELETE" };

        private static readonly string[] Paths =
        {
            "/",
            "/index.html",
            "/api/v1/users",
            "/api/v1/orders",
            "/api/v1/products",
            "/api/v1/auth/login",
            "/static/app.js",
            "/static/styles.css",
            "/health"
        };

        private static int Main(string[] args)
        {
            if (args.Length < 2 || args.Length > 3)
            {
                Console.Error.WriteLine("Ошибка: неверное количество аргументов.");
                Console.Error.WriteLine("Использование: LogHound.Generator <путь_к_файлу> <число_строк> [seed]");
                return 1;
            }

            string outputPath = args[0];
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                Console.Error.WriteLine("Ошибка: путь к файлу не может быть пустым.");
                return 1;
            }

            if (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int lineCount) || lineCount < 1)
            {
                Console.Error.WriteLine("Ошибка: число строк должно быть целым числом больше 0.");
                return 1;
            }

            Random random;
            if (args.Length == 3)
            {
                if (!int.TryParse(args[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seed))
                {
                    Console.Error.WriteLine("Ошибка: seed должен быть целым числом.");
                    return 1;
                }
                random = new Random(seed);
            }
            else
            {
                random = new Random();
            }

            const int attackLength = 8;
            string attackerIp = IpPool[random.Next(IpPool.Length)];

            int attackStartIndex = lineCount <= attackLength
                ? 0
                : random.Next(0, lineCount - attackLength + 1);

            int attackEndIndex = attackStartIndex + attackLength - 1;

            DateTimeOffset currentTime = new(2026, 12, 9, 10, 0, 0, TimeSpan.FromHours(3));

            try
            {
                string? directory = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var writer = new StreamWriter(outputPath, append: false, Encoding.UTF8);

                for (int i = 0; i < lineCount; i++)
                {
                    bool isAttackEntry = i >= attackStartIndex && i <= attackEndIndex;

                    string ip;
                    string method;
                    string path;
                    int status;
                    int size;

                    if (isAttackEntry)
                    {
                        if (i > attackStartIndex)
                        {
                            currentTime = currentTime.AddMilliseconds(random.Next(200, 1100));
                        }

                        ip = attackerIp;
                        method = "POST";
                        path = "/api/v1/auth/login";
                        status = 401;
                        size = random.Next(120, 350);
                    }
                    else
                    {
                        if (i > 0)
                        {
                            currentTime = currentTime.AddSeconds(random.Next(1, 6));
                        }

                        ip = IpPool[random.Next(IpPool.Length)];
                        method = Methods[random.Next(Methods.Length)];
                        path = Paths[random.Next(Paths.Length)];
                        status = PickNormalStatus(random);
                        size = status == 204 ? 0 : random.Next(256, 16384);
                    }

                    string timestamp = currentTime.ToString(LogDateFormat, CultureInfo.InvariantCulture);
                    writer.WriteLine($"{ip} - - [{timestamp}] \"{method} {path} HTTP/1.1\" {status} {size}");
                }
            }
            catch (Exception ex) when (
                ex is IOException ||
                ex is UnauthorizedAccessException ||
                ex is ArgumentException ||
                ex is NotSupportedException)
            {
                Console.Error.WriteLine($"Ошибка при записи файла: {ex.Message}");
                return 2;
            }

            Console.WriteLine($"Сгенерировано строк: {lineCount} -> '{outputPath}'");
            if (lineCount >= attackLength)
            {
                Console.WriteLine($"Вставлена серия из {attackLength} запросов (HTTP 401) для IP {attackerIp} (строки {attackStartIndex + 1}..{attackEndIndex + 1}).");
            }

            return 0;
        }

        private static int PickNormalStatus(Random random)
        {
            int roll = random.Next(100);
            if (roll < 80) return 200;
            if (roll < 88) return 404;
            if (roll < 94) return 403;
            if (roll < 98) return 401;
            return 500;
        }
    }
}
