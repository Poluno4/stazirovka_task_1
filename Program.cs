using System.Text;
using System.Text.RegularExpressions;
using Timer = System.Timers.Timer;

internal class LanguageManager          // класс для управления локализацией 
{
    public bool IsRussian { get; private set; } = true;

    public void ChooseLanguage()
    {
        Console.WriteLine("1. Русский");
        Console.WriteLine("2. English");

        if (int.TryParse(Console.ReadLine(), out int choice))
            IsRussian = choice == 1;
    }

    public string GetText(string ru, string en)
    {
        return IsRussian ? ru : en;
    }
}

internal static class Menu                           // статический класс отображения меню
{
    public static void Show(LanguageManager lang)
    {
        Console.Clear();

        if (lang.IsRussian)                         // при выборе русского языка
        {
            Console.WriteLine("ИГРА В СЛОВА");
            Console.WriteLine("1. Начать игру");
            Console.WriteLine("2. Выбор языка");
            Console.WriteLine("3. Выход");
            Console.Write("Ваш выбор: ");
        }
        else                                        // при выборе английского языка
        {
            Console.WriteLine("THE WORD GAME");
            Console.WriteLine("1. Start Game");
            Console.WriteLine("2. Choose Language");
            Console.WriteLine("3. Exit");
            Console.Write("Your choice: ");
        }
    }

    public static int GetChoice(LanguageManager lang)
    {
        if (!int.TryParse(Console.ReadLine(), out int choice))
            return -1;
        return choice;
    }
}

internal class WordValidator                      // класс для проверки корректности введенных слов
{
    private readonly bool isRussian;
    public WordValidator(bool isRussian)
    {
        this.isRussian = isRussian;
    }

    public bool IsOnlyLetters(string word)        // проверка слов на принадлежание русскому или английскому алфавиту
    {
        if (isRussian)
            return Regex.IsMatch(word, @"^[а-яА-ЯёЁ]+$");
        else
            return Regex.IsMatch(word, @"^[a-zA-Z]+$");
    }

    public bool CanBeMadeFrom(string baseWord, string word)     // проверка можно ли составить слово из базового слова
    {
        var baseLetters = CountLetters(baseWord);
        var wordLetters = CountLetters(word);

        foreach (var kvp in wordLetters)
        {
            if (!baseLetters.ContainsKey(kvp.Key) || baseLetters[kvp.Key] < kvp.Value)
                return false;
        }
        return true;
    }

    private Dictionary<char, int> CountLetters(string s)       // вспомогательный метод для подсчета количества каждой буквы в слове
    {
        Dictionary<char, int> dict = new Dictionary<char, int>();
        foreach (char c in s.ToLower())
        {
            if (!dict.ContainsKey(c))
                dict[c] = 0;
            dict[c]++;
        }
        return dict;
    }
}

internal class Game                                         // основной класс игры
{
    private readonly LanguageManager lang;                  // менеджер локализации
    private readonly WordValidator validator;               // валидатор слов

    public Game(LanguageManager lang)
    {
        this.lang = lang;
        this.validator = new WordValidator(lang.IsRussian);
    }

    public void Start()                                                                       // запуск игры
    {
        Console.Clear();
        Console.WriteLine(lang.GetText("Введите начальное слово (от 8 до 30 букв):",            // запрос базового слова
                                       "Enter the base word (8–30 letters):"));

        string baseWord = Console.ReadLine();
        while (!validator.IsOnlyLetters(baseWord) || baseWord.Length < 8 || baseWord.Length > 30)       // Валидация базового слова
        {
            Console.WriteLine(lang.GetText("Ошибка: слово должно содержать только русские буквы (8–30).",
                                           "Error: only English letters (8–30)."));
            baseWord = Console.ReadLine();
        }

        List<string> usedWords = new List<string>();
        int currentPlayer = 1;

        while (true)                                                    // сам процесс игры
        {
            Console.WriteLine();
            Console.WriteLine(lang.GetText($"Игрок {currentPlayer}, введите слово за 15 секунд:",
                                           $"Player {currentPlayer}, enter a word within 15 seconds:"));

            string word = ReadWordWithTimer(15);

            if (word == null)                                           // проверка на истечение времени
            {
                Console.WriteLine(lang.GetText($"Игрок {currentPlayer} проиграл! Время вышло.",
                                               $"Player {currentPlayer} lost! Time is up."));
                break;
            }

            if (!validator.IsOnlyLetters(word))                         // проверка на использование неверных символов
            {
                Console.WriteLine(lang.GetText($"Игрок {currentPlayer} проиграл! Использованы неверные символы.",
                                               $"Player {currentPlayer} lost! Invalid alphabet."));
                break;
            }

            if (usedWords.Contains(word))                               // проверка повторного использования
            {
                Console.WriteLine(lang.GetText($"Слово уже использовалось! Игрок {currentPlayer} проиграл!",
                                               $"Word already used! Player {currentPlayer} lost."));
                break;
            }

            if (!validator.CanBeMadeFrom(baseWord, word))               // проверка можно ли составить слово из символов базового слова
            {
                Console.WriteLine(lang.GetText($"Нельзя составить из букв исходного слова. Игрок {currentPlayer} проиграл!",
                                               $"Cannot be made from base word. Player {currentPlayer} lost."));
                break;
            }

            usedWords.Add(word);                                        // если все проверки пройдены то слово принимается
            Console.WriteLine(lang.GetText($"Слово принято: {word}", $"Word accepted: {word}"));
            currentPlayer = currentPlayer == 1 ? 2 : 1;                 // переход к следующему раунду
        }

        Console.WriteLine(lang.GetText("Нажмите Enter, чтобы начать новую игру.",           // окончание игры
                                       "Press Enter to start a new game."));
        Console.ReadLine();
        Console.Clear();
    }

    private string ReadWordWithTimer(int seconds)                   // чтение слов с ограничением по времени
    {
        int secondsLeft = seconds;
        StringBuilder buffer = new StringBuilder();
        bool timeExpired = false;
        object lockObj = new object();

        Console.WriteLine(lang.GetText($"Осталось секунд: {secondsLeft}", $"Time left: {secondsLeft}"));
        int timerTop = Console.CursorTop - 1;
        Console.Write("> ");

        Timer timer = new Timer(1000);
        timer.Elapsed += (s, e) =>
        {
            lock (lockObj)
            {
                if (timeExpired) return;
                secondsLeft--;
                if (secondsLeft < 0)
                {
                    timeExpired = true;
                    timer.Stop();
                    return;
                }

                try
                {
                    Console.SetCursorPosition(0, timerTop);
                    Console.Write(new string(' ', Console.WindowWidth - 1));
                    Console.SetCursorPosition(0, timerTop);
                    Console.Write(lang.GetText($"Осталось секунд: {secondsLeft}", $"Time left: {secondsLeft}"));
                    Console.SetCursorPosition(2 + buffer.Length, timerTop + 1);
                }
                catch { }
            }
        };
        timer.Start();              // запуск таймера

        while (!timeExpired)        // ввод слова с клавиатуры
        {
            if (Console.KeyAvailable)
            {
                var key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                    break;
                else if (key.Key == ConsoleKey.Backspace && buffer.Length > 0)
                {
                    buffer.Length--;
                    Console.Write("\b \b");
                }
                else if (char.IsLetter(key.KeyChar))
                {
                    buffer.Append(key.KeyChar);
                    Console.Write(key.KeyChar);
                }
            }
            Thread.Sleep(50);
        }

        timer.Stop();                   // остановка таймера
        Console.WriteLine();

        if (timeExpired && buffer.Length == 0)
            return null;

        return buffer.ToString().ToLower();
    }
}

internal class Program                  // главный класс программы
{
    static void Main()                  // вход в программу
    {
        LanguageManager languageManager = new LanguageManager();        // создаем менеджер локализации
        int choice = 0;

        do                                                                 // главный цикл программы
        {
            Menu.Show(languageManager);
            choice = Menu.GetChoice(languageManager);

            switch (choice)
            {
                case 1:
                    Game game = new Game(languageManager);
                    game.Start();
                    break;
                case 2:
                    languageManager.ChooseLanguage();
                    break;
                case 3:
                    Console.WriteLine(languageManager.IsRussian ? "Выход" : "Exit");
                    break;
                default:
                    Console.WriteLine(languageManager.IsRussian ? "Ошибка ввода!" : "Input error!");
                    break;
            }

        } while (choice != 3);
    }
}