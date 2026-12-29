using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

const string notesFilePath = "notes.json";
var noteManager = new NoteManager();
noteManager.LoadFromFile(notesFilePath);

while (true)
{
    Console.WriteLine("1 - Нотатки (додати, редагувати, видалити, зберегти)");
    Console.WriteLine("2 - Навігація по директорії та перегляд підпапки");
    Console.WriteLine("3 - Сортування/групування файлів у папці за типом");
    Console.WriteLine("4 - Дерево файлової структури (рекурсивно)");
    Console.WriteLine("5 - Велика літера на початку кожного рядка/речення (LINQ + extension)");
    Console.WriteLine("6 - Копіювання непорожніх рядків із форматуванням до N символів");
    Console.WriteLine("0 - Вихід");
    Console.Write("Вибір: ");

    switch (Console.ReadLine()?.Trim())
    {
        case "1":
            RunNotesMenu(noteManager, notesFilePath);
            break;
        case "2":
            NavigateDirectory();
            break;
        case "3":
            GroupFilesByType();
            break;
        case "4":
            ShowDirectoryTree();
            break;
        case "5":
            CapitalizeFileLines();
            break;
        case "6":
            CopyFormattedLines();
            break;
        case "0":
            return;
        default:
            Console.WriteLine("Невірний пункт.");
            break;
    }

    Console.WriteLine();
}

static void RunNotesMenu(NoteManager manager, string filePath)
{
    while (true)
    {
        Console.WriteLine("  1 - Список нотаток");
        Console.WriteLine("  2 - Додати нотатку");
        Console.WriteLine("  3 - Редагувати нотатку");
        Console.WriteLine("  4 - Видалити нотатку");
        Console.WriteLine("  5 - Зберегти у файл");
        Console.WriteLine("  0 - Назад");
        Console.Write("  Вибір: ");

        string? choice = Console.ReadLine()?.Trim();
        if (choice == "0") return;

        switch (choice)
        {
            case "1":
                var list = manager.GetAll();
                if (list.Count == 0)
                {
                    Console.WriteLine("  Нотаток немає.");
                    break;
                }
                for (int i = 0; i < list.Count; i++)
                {
                    var n = list[i];
                    Console.WriteLine($"  [{i}] {n.Title} ({n.CreatedAt:yyyy-MM-dd HH:mm}) — {n.Text}");
                }
                break;

            case "2":
                Console.Write("  Заголовок: ");
                string title = Console.ReadLine() ?? "";
                Console.Write("  Текст: ");
                string text = Console.ReadLine() ?? "";
                manager.Add(title, text);
                Console.WriteLine("  Додано.");
                break;

            case "3":
                Console.Write("  Індекс нотатки: ");
                if (int.TryParse(Console.ReadLine(), out int editIdx))
                {
                    Console.Write("  Новий заголовок: ");
                    string newTitle = Console.ReadLine() ?? "";
                    Console.Write("  Новий текст: ");
                    string newText = Console.ReadLine() ?? "";
                    Console.WriteLine(manager.Edit(editIdx, newTitle, newText) ? "  Оновлено." : "  Невірний індекс.");
                }
                break;

            case "4":
                Console.Write("  Індекс нотатки: ");
                if (int.TryParse(Console.ReadLine(), out int delIdx))
                    Console.WriteLine(manager.Delete(delIdx) ? "  Видалено." : "  Невірний індекс.");
                break;

            case "5":
                manager.SaveToFile(filePath);
                Console.WriteLine($"  Збережено у {Path.GetFullPath(filePath)}");
                break;
        }
    }
}

static void NavigateDirectory()
{
    Console.Write("Шлях до директорії: ");
    string? path = Console.ReadLine()?.Trim().Trim('"');
    if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
    {
        Console.WriteLine("Директорію не знайдено.");
        return;
    }

    PrintDirectoryEntries(path);

    Console.Write("Введіть назву підпапки для переходу (або Enter для пропуску): ");
    string? subName = Console.ReadLine()?.Trim();
    if (!string.IsNullOrWhiteSpace(subName))
    {
        string subPath = Path.Combine(path, subName);
        if (Directory.Exists(subPath))
        {
            Console.WriteLine($"=== Вміст {subPath} ===");
            PrintDirectoryEntries(subPath);
        }
        else
        {
            Console.WriteLine("Підпапку не знайдено.");
        }
    }
}

static void PrintDirectoryEntries(string dirPath)
{
    foreach (var dir in Directory.GetDirectories(dirPath))
        Console.WriteLine($"  [DIR]  {Path.GetFileName(dir)}");

    foreach (var file in Directory.GetFiles(dirPath))
        Console.WriteLine($"  [FILE] {Path.GetFileName(file)}");
}

static void GroupFilesByType()
{
    Console.Write("Шлях до папки з файлами: ");
    string? dir = Console.ReadLine()?.Trim().Trim('"');
    if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
    {
        Console.WriteLine("Папку не знайдено.");
        return;
    }

    var groups = Directory.GetFiles(dir)
        .GroupBy(f =>
        {
            string ext = Path.GetExtension(f).ToLowerInvariant();
            return string.IsNullOrEmpty(ext) ? "(без розширення)" : ext;
        })
        .OrderBy(g => g.Key);

    foreach (var group in groups)
    {
        Console.WriteLine($"Тип {group.Key} ({group.Count()}):");
        foreach (var file in group.OrderBy(Path.GetFileName))
            Console.WriteLine($"  - {Path.GetFileName(file)}");
    }
}

static void ShowDirectoryTree()
{
    Console.Write("Шлях до папки: ");
    string? path = Console.ReadLine()?.Trim().Trim('"');
    if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
    {
        Console.WriteLine("Папку не знайдено.");
        return;
    }

    Console.WriteLine(path);
    PrintTreeRecursive(path, "");
}

static void PrintTreeRecursive(string dir, string indent)
{
    string[] dirs = [];
    string[] files = [];
    try
    {
        dirs = Directory.GetDirectories(dir);
        files = Directory.GetFiles(dir);
    }
    catch (UnauthorizedAccessException)
    {
        Console.WriteLine($"{indent}└── [Немає доступу]");
        return;
    }

    for (int i = 0; i < dirs.Length; i++)
    {
        bool isLast = i == dirs.Length - 1 && files.Length == 0;
        Console.WriteLine($"{indent}{(isLast ? "└── " : "├── ")}{Path.GetFileName(dirs[i])}/");
        PrintTreeRecursive(dirs[i], indent + (isLast ? "    " : "│   "));
    }

    for (int i = 0; i < files.Length; i++)
    {
        bool isLast = i == files.Length - 1;
        Console.WriteLine($"{indent}{(isLast ? "└── " : "├── ")}{Path.GetFileName(files[i])}");
    }
}

static void CapitalizeFileLines()
{
    Console.Write("Шлях до текстового файлу: ");
    string? path = Console.ReadLine()?.Trim().Trim('"');
    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
    {
        Console.WriteLine("Файл не знайдено.");
        return;
    }

    var updatedLines = File.ReadAllLines(path, Encoding.UTF8)
        .Select(line => line.CapitalizeFirstLetter())
        .ToList();

    File.WriteAllLines(path, updatedLines, Encoding.UTF8);
    Console.WriteLine($"Оновлено рядків: {updatedLines.Count}");
}

static void CopyFormattedLines()
{
    Console.Write("Шлях до вхідного файлу (f): ");
    string? sourcePath = Console.ReadLine()?.Trim().Trim('"');
    Console.Write("Шлях до вихідного файлу (g): ");
    string? destPath = Console.ReadLine()?.Trim().Trim('"');
    Console.Write("Максимальна довжина рядка (n): ");

    if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath) ||
        string.IsNullOrWhiteSpace(destPath) || !int.TryParse(Console.ReadLine(), out int n) || n <= 0)
    {
        Console.WriteLine("Некоректні параметри.");
        return;
    }

    var resultLines = File.ReadLines(sourcePath, Encoding.UTF8)
        .Where(line => !string.IsNullOrWhiteSpace(line))
        .Select(line => line.Length > n ? line[..n] : line.PadRight(n, ' '));

    File.WriteAllLines(destPath, resultLines, Encoding.UTF8);
    Console.WriteLine("Файл успішно записано.");
}

sealed class Note
{
    public string Title { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

sealed class NoteManager
{
    private readonly List<Note> _notes = [];

    public IReadOnlyList<Note> GetAll() => _notes;

    public void Add(string title, string text) =>
        _notes.Add(new Note { Title = title, Text = text, CreatedAt = DateTime.Now });

    public bool Edit(int index, string title, string text)
    {
        if (index < 0 || index >= _notes.Count) return false;
        _notes[index].Title = title;
        _notes[index].Text = text;
        return true;
    }

    public bool Delete(int index)
    {
        if (index < 0 || index >= _notes.Count) return false;
        _notes.RemoveAt(index);
        return true;
    }

    public void SaveToFile(string path)
    {
        string json = JsonSerializer.Serialize(_notes, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json, Encoding.UTF8);
    }

    public void LoadFromFile(string path)
    {
        if (!File.Exists(path)) return;
        string json = File.ReadAllText(path, Encoding.UTF8);
        var loaded = JsonSerializer.Deserialize<List<Note>>(json);
        _notes.Clear();
        if (loaded is not null) _notes.AddRange(loaded);
    }
}

static class StringExtensions
{
    public static string CapitalizeFirstLetter(this string value)
    {
        if (string.IsNullOrEmpty(value)) return value;

        for (int i = 0; i < value.Length; i++)
        {
            if (char.IsLetter(value[i]))
            {
                return value[..i] + char.ToUpper(value[i]) + value[(i + 1)..];
            }
        }

        return value;
    }
}