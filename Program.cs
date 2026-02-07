using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

class Program
{
    // Простой прогресс-бар
    static void ShowProgress(int current, int total)
    {
        int width = 30;
        double percentage = (double)current / total;
        int progress = (int)(percentage * width);

        Console.CursorLeft = 0;
        Console.Write("[");
        Console.Write(new string('#', progress));
        Console.Write(new string('-', width - progress));
        Console.Write($"] {percentage:P1} ({current}/{total})");
    }

    // Создаем и сохраняем данные
    static void CreateFiles()
    {
        Console.WriteLine("Создание 50 объектов...");

        var random = new Random();
        var files = new[] { "file1.txt", "file2.txt", "file3.txt", "file4.txt", "file5.txt" };

        // Создаем 50 объектов
        var allObjects = new List<string>();
        for (int i = 1; i <= 50; i++)
        {
            if (i % 2 == 0)
            {
                // Bike
                var bikeTypes = new[] { "Mountain", "City", "Road", "Hybrid", "Electric", "BMX" };
                var type = bikeTypes[random.Next(bikeTypes.Length)];
                allObjects.Add($"BIKE|ID-{i:000}|Bike {i}|SN{i:000}|{type}");
            }
            else
            {
                // Manufacturer
                var isChild = random.Next(2) == 0;
                allObjects.Add($"MAN|ID-{i:000}|Manufacturer {i}|Address {i}|{isChild}");
            }
        }

        // Перемешиваем и распределяем по файлам (по 10 в каждый)
        allObjects = allObjects.OrderBy(x => random.Next()).ToList();

        for (int i = 0; i < 5; i++)
        {
            File.WriteAllLines(files[i], allObjects.Skip(i * 10).Take(10));
        }

        Console.WriteLine($"\nФайлы созданы: {string.Join(", ", files)}");
    }

    // Читаем файлы параллельно
    static async Task<ConcurrentDictionary<string, List<string>>> ReadFilesAsync()
    {
        var files = new[] { "file1.txt", "file2.txt", "file3.txt", "file4.txt", "file5.txt" };
        var resultDict = new ConcurrentDictionary<string, List<string>>();

        Console.WriteLine("\nЧтение файлов в 5 потоках...");

        // Счетчик прогресса
        int totalLines = 50;
        int readLines = 0;

        // Создаем задачи для каждого файла
        var tasks = files.Select(async fileName =>
        {
            try
            {
                var lines = await File.ReadAllLinesAsync(fileName);
                var sortedLines = lines.OrderBy(line =>
                {
                    // Сортируем по ID (второе поле после разделителя)
                    var parts = line.Split('|');
                    return parts.Length > 1 ? parts[1] : "";
                }).ToList();

                resultDict[fileName] = sortedLines;

                // Обновляем прогресс
                Interlocked.Add(ref readLines, lines.Length);
                ShowProgress(readLines, totalLines);

                await Task.Delay(100); // Имитация долгого чтения
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка чтения {fileName}: {ex.Message}");
            }
        });

        // Ждем завершения всех задач
        await Task.WhenAll(tasks);

        Console.WriteLine("\nЧтение завершено!");
        return resultDict;
    }

    // Выводим результаты
    static void PrintResults(ConcurrentDictionary<string, List<string>> dict)
    {
        Console.WriteLine("\n=== РЕЗУЛЬТАТЫ ===");

        foreach (var file in dict.Keys.OrderBy(k => k))
        {
            Console.WriteLine($"\n {file}:");
            var lines = dict[file];

            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var parts = line.Split('|');

                if (parts[0] == "BIKE")
                {
                    Console.WriteLine($"  {i + 1}. Велосипед: {parts[2]} (ID: {parts[1]})");
                }
                else if (parts[0] == "MAN")
                {
                    Console.WriteLine($"  {i + 1}. Производитель: {parts[2]} (ID: {parts[1]})");
                }
            }
        }
    }

    // Основной метод
    static async Task Main()
    {
        Console.WriteLine("=== ПРОСТОЕ ПРИЛОЖЕНИЕ ДЛЯ ОБРАБОТКИ ДАННЫХ ===\n");

        // 1. Создаем файлы
        CreateFiles();

        // 2. Читаем параллельно
        var results = await ReadFilesAsync();

        // 3. Выводим результаты
        PrintResults(results);

        // 4. Очищаем файлы
        Console.WriteLine("\nОчистка временных файлов...");
        foreach (var file in Directory.GetFiles(".", "*.txt"))
        {
            if (file.Contains("file"))
            {
                File.Delete(file);
                Console.WriteLine($"Удален: {file}");
            }
        }

        Console.WriteLine("\nГотово! Нажмите любую клавишу...");
        Console.ReadKey();
    }
}
