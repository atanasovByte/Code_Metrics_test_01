using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace test_01
{
    public class StudentManager
    {

        // -------- State i  consts --------
        private readonly List<Student> _students = new();
        private readonly Random _rnd = new();

        private const string StudentsFile = "students.txt";
        private const string GradesFile = "grades.txt";
        private const string CsvFile = "students.csv";

        private enum MainAction { Add = 1, Remove = 2, List = 3, Find = 4, Txt = 5, Reports = 6, Exit = 7 }
        private enum TxtAction { Save = 1, Load = 2 }
        private enum RepAction { TopN = 1, Average = 2, ExportCsv = 3 }

        public void Run()
        {
            Say("=== Student Management Console (TXT + CSV) — Command Router ===");

            bool running = true;

            
            var mainRouter = new Dictionary<MainAction, Action>
            {
                { MainAction.Add,     AddStudent    },
                { MainAction.Remove,  RemoveStudent },
                { MainAction.List,    ListAll       },
                { MainAction.Find,    FindStudent   },
                { MainAction.Txt,     ShowTxtMenu   },
                { MainAction.Reports, ShowReportsMenu },
                { MainAction.Exit,    () => { running = false; Say("Goodbye!"); } }
            };

            while (running)
            {
                PrintMainMenu();
                var action = ReadEnum<MainAction>("Choice: ");
                if (mainRouter.TryGetValue(action, out var act)) act();
                else SayWarn("Invalid choice!");
            }

            PrintSessionSummary();
        }

        // =========helpers =========
        private static void Say(string msg) => Console.WriteLine(msg);
        private static void SayWarn(string msg) => Console.WriteLine(msg);

        private static string Ask(string label)
        {
            Console.Write(label);
            return Console.ReadLine() ?? string.Empty;
        }

        private static bool Confirm(string msg)
            => Ask($"{msg} (y/n): ").Equals("y", StringComparison.OrdinalIgnoreCase);

        private static TEnum ReadEnum<TEnum>(string label) where TEnum : struct, Enum
        {
            Console.Write(label);
            var s = Console.ReadLine();
            return int.TryParse(s, out var n) && Enum.IsDefined(typeof(TEnum), n)
                ? (TEnum)Enum.ToObject(typeof(TEnum), n)
                : default;
        }

        private static void PrintMainMenu()
        {
            Console.WriteLine();
            Console.WriteLine("1) Add student");
            Console.WriteLine("2) Remove student");
            Console.WriteLine("3) List all");
            Console.WriteLine("4) Find");
            Console.WriteLine("5) Save/Load (txt only)");
            Console.WriteLine("6) Reports (CSV export)");
            Console.WriteLine("7) Exit");
        }

        private static bool ValidateName(string name)
        {
            if (!string.IsNullOrWhiteSpace(name)) return true;
            SayWarn("Invalid name!");
            return false;
        }

        private int IndexOfStudent(string name)
            => _students.FindIndex(s => s.Name.Equals(name, StringComparison.Ordinal));

        private static string? DescribeName(string name)
        {
            if (name.Length > 12 && (name.StartsWith("A") || name.StartsWith("B")))
                return "  -> Long A/B name";
            if (name.Contains(' ') && !name.EndsWith("a", StringComparison.OrdinalIgnoreCase))
                return "  -> Multi-part name";
            return null;
        }

        // ========= Operations =========
        private void AddStudent()
        {
            var name = Ask("Enter name: ").Trim();
            if (!ValidateName(name)) return;

            if (IndexOfStudent(name) >= 0)
            {
                SayWarn("Already exists!");
                return;
            }

            if (name.Length is < 2 or > 40)
                Say("Suspicious name, but adding anyway…");

            _students.Add(new Student(name, _rnd.Next(2, 7)));
        }

        private void RemoveStudent()
        {
            var arg = Ask("Enter name to remove or 'all': ").Trim();
            if (arg.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                if (!Confirm("Are you sure")) { Say("Canceled."); return; }
                _students.Clear(); Say("Everything removed."); return;
            }

            var idx = IndexOfStudent(arg);
            if (idx < 0) { SayWarn("Not found."); return; }

            _students.RemoveAt(idx);
            Say($"Removed {arg}");
        }


        private void ListAll()
        {
            Say("=== All students ===");
            if (_students.Count == 0) { Say("No students."); return; }

            for (int i = 0; i < _students.Count; i++)
            {
                var s = _students[i];
                Console.WriteLine($"{i + 1}. {s.Name} (grade {s.Grade})");
                var note = DescribeName(s.Name);
                if (note is not null) Say(note);
            }
        }

        private void FindStudent()
        {
            var q = Ask("Name to find (case-insensitive, partial ok): ");
            if (string.IsNullOrWhiteSpace(q)) { SayWarn("Nothing matched."); return; }

            var results = _students.Where(s =>
                s.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                (s.Grade >= 5 && q.Contains("best", StringComparison.OrdinalIgnoreCase)));

            var any = false;
            foreach (var s in results) { Say($"Found: {s.Name}"); any = true; }
            if (!any) SayWarn("Nothing matched.");
        }

        // ========= TXT I/O helpers =========
        private static bool TryReadAllLines(string path, out string[] lines)
        {
            lines = Array.Empty<string>();
            try
            {
                if (!File.Exists(path)) return false;
                lines = File.ReadAllLines(path);
                return true;
            }
            catch (Exception ex)
            {
                SayWarn($"Read failed ({path}): {ex.Message}");
                return false;
            }
        }

        private static bool TryWriteAllLines(string path, IEnumerable<string> lines, string okMsg)
        {
            try
            {
                File.WriteAllLines(path, lines);
                Say(okMsg);
                return true;
            }
            catch (Exception ex)
            {
                SayWarn($"Write failed ({path}): {ex.Message}");
                return false;
            }
        }

        // ========= TXT menu (router) =========
        private void ShowTxtMenu()
        {
            Say("\n1) Save TXT   2) Load TXT");
            var sub = ReadEnum<TxtAction>("Pick: ");

            var txtRouter = new Dictionary<TxtAction, Action>
            {
                { TxtAction.Save, SaveTxt },
                { TxtAction.Load, LoadTxt }
            };

            if (txtRouter.TryGetValue(sub, out var act)) act();
            else SayWarn("Unknown sub-option.");
        }

        private void SaveTxt()
        {
            var ok1 = TryWriteAllLines(StudentsFile, _students.Select(s => s.Name), "Saved students.txt.");
            var ok2 = TryWriteAllLines(GradesFile, _students.Select(s => $"{s.Name},{s.Grade}"), "Saved grades.txt.");
            if (ok1 && ok2) Say("Saved TXT files.");
        }

        private void LoadTxt()
        {
            TryReadAllLines(StudentsFile, out var names);
            TryReadAllLines(GradesFile, out var gradeLines);

            var grades = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var line in gradeLines)
            {
                var parts = line.Split(',');
                if (parts.Length == 2 && int.TryParse(parts[1], out var g))
                    grades[parts[0]] = g;
            }

            _students.Clear();
            foreach (var n in names)
            {
                var name = n?.Trim();
                if (string.IsNullOrEmpty(name)) continue;
                var grade = grades.TryGetValue(name, out var g) ? g : 0;
                _students.Add(new Student(name, grade));
            }

            Say("Loaded TXT.");
        }

        // ========= Reports router=========
        private void ShowReportsMenu()
        {
            Say("\n1) Top N   2) Avg grade   3) Export CSV");
            var rep = ReadEnum<RepAction>("Pick: ");

            var repRouter = new Dictionary<RepAction, Action>
            {
                { RepAction.TopN,      ReportTopN    },
                { RepAction.Average,   ReportAverage },
                { RepAction.ExportCsv, ExportCsv     }
            };

            if (repRouter.TryGetValue(rep, out var act)) act();
            else SayWarn("Unknown report.");
        }

        private void ReportTopN()
        {
            var ns = Ask("N = ");
            if (!int.TryParse(ns, out var N) || N <= 0) { SayWarn("Invalid N."); return; }

            foreach (var s in _students.OrderByDescending(s => s.Grade).Take(N))
                Say($"{s.Name} -> {s.Grade}");
        }

        private void ReportAverage()
        {
            if (_students.Count == 0) { SayWarn("No grades."); return; }

            var avg = _students.Average(s => s.Grade);
            Say("Average: " + avg.ToString("0.00"));

            Say(avg switch
            {
                >= 5 when _students.Count > 0 => "Great class!",
                < 3 => "Needs work.",
                _ => "Mediocre."
            });
        }

        private void ExportCsv()
        {
            try
            {
                var lines = new List<string> { "Name,Grade" };
                lines.AddRange(_students.Select(s => $"{s.Name},{s.Grade}"));
                File.WriteAllLines(CsvFile, lines);   
                Say("CSV exported.");
            }
            catch (Exception ex)
            {
                SayWarn("CSV failed: " + ex.Message);
            }
        }

        // ========= Summary =========
        private void PrintSessionSummary()
        {
            if (_students.Count == 0) { Say("Session produced no data."); return; }
            if (_students.Count > 15 || _students.Any(s => s.Grade == 6)) { Say("Eventful session."); return; }
            Say("Normal session.");
        }
    }
}
