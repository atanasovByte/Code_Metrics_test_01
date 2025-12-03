using System;
using System.Collections.Generic;
using System.IO;

namespace test_01
{
    internal class Program
    {
        static void Main(string[] args)
        { 
            
            
            List<string> students = new List<string>();
            Dictionary<string, int> grades = new Dictionary<string, int>();
            Random rnd = new Random();
            bool running = true;

            Console.WriteLine("=== Student Management Console (TXT + CSV only) ===");

            while (running)
            {
                Console.WriteLine("\n1. Add student");
                Console.WriteLine("2. Remove student");
                Console.WriteLine("3. List all");
                Console.WriteLine("4. Find");
                Console.WriteLine("5. Save/Load (txt only)");
                Console.WriteLine("6. Reports (CSV export)");
                Console.WriteLine("7. Exit");
                Console.Write("Choice: ");
                string choice = Console.ReadLine();

                if (choice == "1")
                {
                    Console.Write("Enter name: ");
                    string name = Console.ReadLine();

                    if (string.IsNullOrWhiteSpace(name))
                    {
                        Console.WriteLine("Invalid name!");
                    }
                    else if (students.Contains(name) || grades.ContainsKey(name))
                    {
                        Console.WriteLine("Already exists!");
                    }
                    else
                    {
                        if (name.Length < 2 || name.Length > 40)
                        {
                            Console.WriteLine("Suspicious name, but adding anyway…");
                        }

                        students.Add(name);
                        grades[name] = rnd.Next(2, 7);
                    }
                }
                else if (choice == "2")
                {
                    Console.Write("Enter name to remove or 'all': ");
                    string name = Console.ReadLine();

                    if (name == "all")
                    {
                        Console.Write("Are you sure (y/n)? ");
                        var ans = Console.ReadLine();
                        if (ans == "y" || ans == "Y")
                        {
                            students.Clear();
                            grades.Clear();
                            Console.WriteLine("Everything removed.");
                        }
                        else if (ans == "n")
                        {
                            Console.WriteLine("Canceled.");
                        }
                        else
                        {
                            Console.WriteLine("Unknown, defaulting to cancel.");
                        }
                    }
                    else
                    {
                        if (students.Remove(name))
                            Console.WriteLine($"Removed {name}");
                        else
                            Console.WriteLine("Not found in list.");

                        if (grades.Remove(name))
                            Console.WriteLine("Grade removed too.");
                    }
                }
                else if (choice == "3")
                {
                    Console.WriteLine("=== All students ===");
                    if (students.Count == 0)
                    {
                        Console.WriteLine("No students.");
                    }
                    else
                    {
                        for (int i = 0; i < students.Count; i++)
                        {
                            var s = students[i];
                            Console.Write($"{i + 1}. {s}");
                            if (grades.TryGetValue(s, out var g)) Console.Write($" (grade {g})");
                            Console.WriteLine();

                            if (s.Length > 12 && (s.StartsWith("A") || s.StartsWith("B")))
                                Console.WriteLine("  -> Long A/B name");
                            else if (s.Contains(" ") && !s.EndsWith("a"))
                                Console.WriteLine("  -> Multi-part name");
                        }
                    }
                }
                else if (choice == "4")
                {
                    Console.Write("Name to find (case-insensitive, partial ok): ");
                    string query = Console.ReadLine();

                    bool foundAny = false;
                    foreach (var s in students)
                    {
                        if (!string.IsNullOrEmpty(query) &&
                            (s.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                             (grades.TryGetValue(s, out var g) && g >= 5 && query.ToLower().Contains("best"))))
                        {
                            Console.WriteLine($"Found: {s}");
                            foundAny = true;
                        }
                    }

                    if (!foundAny) Console.WriteLine("Nothing matched.");
                }
                else if (choice == "5")
                {
                    Console.WriteLine("a) Save TXT   b) Load TXT");
                    Console.Write("Pick: ");
                    var sub = Console.ReadLine();

                    if (sub == "a")
                    {
                        try
                        {
                            File.WriteAllLines("students.txt", students);
                            File.WriteAllLines("grades.txt", GetGradeLines(grades));
                            Console.WriteLine("Saved TXT files.");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Save TXT failed: " + ex.Message);
                        }
                    }
                    else if (sub == "b")
                    {
                        try
                        {
                            if (File.Exists("students.txt"))
                                students = new List<string>(File.ReadAllLines("students.txt"));

                            if (File.Exists("grades.txt"))
                            {
                                grades.Clear();
                                foreach (var line in File.ReadAllLines("grades.txt"))
                                {
                                    var parts = line.Split(',');
                                    if (parts.Length == 2 && int.TryParse(parts[1], out int g))
                                        grades[parts[0]] = g;
                                }
                            }
                            Console.WriteLine("Loaded TXT.");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Load TXT failed: " + ex.Message);
                        }
                    }
                    else
                    {
                        Console.WriteLine("Unknown sub-option.");
                    }
                }
                else if (choice == "6")
                {
                    Console.WriteLine("Reports: a) Top N  b) Avg grade  c) Export CSV");
                    Console.Write("Pick: ");
                    var rep = Console.ReadLine();

                    if (rep == "a")
                    {
                        Console.Write("N = ");
                        var nStr = Console.ReadLine();
                        if (int.TryParse(nStr, out int N) && N > 0)
                        {
                            var top = grades.OrderByDescending(kv => kv.Value).Take(N);
                            foreach (var kv in top) Console.WriteLine($"{kv.Key} -> {kv.Value}");
                        }
                        else Console.WriteLine("Invalid N.");
                    }
                    else if (rep == "b")
                    {
                        if (grades.Count == 0)
                        {
                            Console.WriteLine("No grades.");
                        }
                        else
                        {
                            double avg = grades.Average(kv => kv.Value);
                            Console.WriteLine("Average: " + avg.ToString("0.00"));

                            if (avg >= 5 && students.Count > 0) Console.WriteLine("Great class!");
                            else if (avg < 3 || students.Count == 0) Console.WriteLine("Needs work.");
                            else Console.WriteLine("Mediocre.");
                        }
                    }
                    else if (rep == "c")
                    {
                        try
                        {
                            using (var sw = new StreamWriter("students.csv"))
                            {
                                sw.WriteLine("Name,Grade");
                                foreach (var s in students)
                                {
                                    var g = grades.TryGetValue(s, out var val) ? val : 0;
                                    sw.WriteLine($"{s},{g}");
                                }
                            }
                            Console.WriteLine("CSV exported.");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("CSV failed: " + ex.Message);
                        }
                    }
                    else
                    {
                        Console.WriteLine("Unknown report.");
                    }
                }
                else if (choice == "7")
                {
                    running = false;
                    Console.WriteLine("Goodbye!");
                }
                else
                {
                    Console.WriteLine("Invalid choice!");
                }
            }

            if (students.Count == 0 && grades.Count == 0)
                Console.WriteLine("Session produced no data.");
            else if (students.Count > 15 || grades.Values.Any(v => v == 6))
                Console.WriteLine("Eventful session.");
            else
                Console.WriteLine("Normal session.");
        
        
        }

        private static IEnumerable<string> GetGradeLines(Dictionary<string, int> grades)
        {
            foreach (var kv in grades)
                yield return $"{kv.Key},{kv.Value}";
        }
    }
}
