using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

public class MockCPH
{
    public readonly Dictionary<string, object> Globals = new Dictionary<string, object>();
    public readonly List<string> Messages = new List<string>();
    public readonly List<string> ActionsRun = new List<string>();
    public Action<int> OnWait;

    public T GetGlobalVar<T>(string varName, bool persisted = false)
    {
        if (Globals.TryGetValue(varName, out object val) && val is T typed)
            return typed;
        return default(T);
    }

    public void SetGlobalVar(string varName, object value, bool persisted = false)
    {
        Globals[varName] = value;
    }

    public void SendMessage(string message)
    {
        Messages.Add(message);
    }

    public void Wait(int milliseconds)
    {
        OnWait?.Invoke(milliseconds);
    }

    public bool RunAction(string actionName, bool runImmediately = true)
    {
        ActionsRun.Add(actionName);
        return true;
    }
}

namespace QuizzStartNs
{
    public class CPHProxy : MockCPH { }
}

namespace QuizzStopNs
{
    public class CPHProxy : MockCPH { }
}

public static class Program
{
    private static int _passed = 0;
    private static int _failed = 0;

    private static string CreateTempQuestionsFile()
    {
        string path = Path.Combine(Path.GetTempPath(), "quizz_test_" + Guid.NewGuid().ToString("N") + ".txt");
        File.WriteAllLines(path, new[]
        {
            "Capitale de la France ?|Paris",
            "Combien de coeurs a une pieuvre ?|3"
        });
        return path;
    }

    private static (MockCPH cph, QuizzStartNs.CPHInline start, QuizzStopNs.CPHInline stop) CreateRig(string filePath)
    {
        var cph = new MockCPH();
        var start = new QuizzStartNs.CPHInline();
        start.FILE_PATH = filePath;
        var stop = new QuizzStopNs.CPHInline();

        // Inject shared MockCPH via CPH property on both wrappers
        typeof(QuizzStartNs.CPHInline).GetProperty("CPH").SetValue(start, cph);
        typeof(QuizzStopNs.CPHInline).GetProperty("CPH").SetValue(stop, cph);
        return (cph, start, stop);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new Exception("ASSERT FAILED: " + message);
    }

    private static void RunTest(string name, Action test)
    {
        try
        {
            test();
            _passed++;
            Console.WriteLine($"[PASS] {name}");
        }
        catch (Exception ex)
        {
            _failed++;
            Console.WriteLine($"[FAIL] {name}: {ex.Message}");
        }
    }

    public static int Main()
    {
        string qFile = CreateTempQuestionsFile();
        try
        {
            RunTest("1. Arrêt pendant une question", () =>
            {
                var (cph, start, stop) = CreateRig(qFile);
                bool stopped = false;
                cph.OnWait = ms =>
                {
                    if (!stopped && ms == 500)
                    {
                        stopped = true;
                        stop.Execute();
                    }
                };

                start.Execute();

                Assert(!cph.GetGlobalVar<bool>("Quizz_IsActive"), "Quizz_IsActive doit être false");
                Assert(!cph.GetGlobalVar<bool>("Quizz_StopRequested"), "Quizz_StopRequested doit être false");
                Assert(cph.ActionsRun.Count(a => a == "QuizzTop") == 1, "QuizzTop doit être appelé exactement 1 fois");
                Assert(!cph.Messages.Any(m => m.Contains("[2/2]")), "Aucune question suivante ne doit être posée");
                Assert(!cph.Messages.Any(m => m.Contains("Temps écoulé")), "La réponse ne doit pas être révélée");
                Assert(cph.Messages.Any(m => m.Contains("Arrêt du quizz demandé")), "L'accusé de réception doit être envoyé");
            });

            RunTest("2. Arrêt pendant la pause de 3 s entre questions", () =>
            {
                var (cph, start, stop) = CreateRig(qFile);
                int wait3000Count = 0;
                cph.OnWait = ms =>
                {
                    if (ms == 500)
                    {
                        cph.SetGlobalVar("Quizz_QuestionAnswered", true);
                        cph.SetGlobalVar("Quizz_Winner", "Alice");
                    }
                    else if (ms == 3000)
                    {
                        wait3000Count++;
                        if (wait3000Count == 2) // pause entre Q1 et Q2
                            stop.Execute();
                    }
                };

                start.Execute();

                Assert(!cph.GetGlobalVar<bool>("Quizz_IsActive"), "Quizz_IsActive doit être false");
                Assert(cph.ActionsRun.Count(a => a == "QuizzTop") == 1, "QuizzTop doit être appelé 1 fois");
                Assert(cph.Messages.Any(m => m.Contains("Bravo @Alice")), "La question 1 résolue doit afficher Bravo");
                Assert(!cph.Messages.Any(m => m.Contains("[2/2]")), "Aucune question 2 ne doit être posée");
            });

            RunTest("3. Arrêt avant la première question", () =>
            {
                var (cph, start, stop) = CreateRig(qFile);
                cph.OnWait = ms =>
                {
                    if (ms == 3000)
                        stop.Execute();
                };

                start.Execute();

                Assert(!cph.GetGlobalVar<bool>("Quizz_IsActive"), "Quizz_IsActive doit être false");
                Assert(cph.ActionsRun.Count(a => a == "QuizzTop") == 1, "QuizzTop doit être appelé 1 fois");
                Assert(!cph.Messages.Any(m => m.Contains("[1/2]")), "Aucune question ne doit être posée");
            });

            RunTest("4. Double !quizzstop (idempotent)", () =>
            {
                var (cph, start, stop) = CreateRig(qFile);
                bool called = false;
                cph.OnWait = ms =>
                {
                    if (!called && ms == 500)
                    {
                        called = true;
                        stop.Execute();
                        stop.Execute();
                    }
                };

                start.Execute();

                Assert(cph.Messages.Count(m => m.Contains("Arrêt du quizz demandé")) == 1, "Un seul accusé de réception doit être envoyé");
            });

            RunTest("5. !quizzstop sans session", () =>
            {
                var (cph, _, stop) = CreateRig(qFile);
                stop.Execute();

                Assert(cph.Messages.Count == 1 && cph.Messages[0].Contains("Aucun quizz en cours"), "Message d'erreur attendu");
                Assert(!cph.GetGlobalVar<bool>("Quizz_StopRequested"), "Quizz_StopRequested ne doit pas être modifié");
                Assert(!cph.GetGlobalVar<bool>("Quizz_IsActive"), "Quizz_IsActive ne doit pas être modifié");
            });

            RunTest("6. Fin naturelle sans arrêt (régression)", () =>
            {
                var (cph, start, _) = CreateRig(qFile);
                start.Execute();

                Assert(!cph.GetGlobalVar<bool>("Quizz_IsActive"), "Quizz_IsActive doit être false");
                Assert(cph.ActionsRun.Count(a => a == "QuizzTop") == 1, "QuizzTop doit être appelé 1 fois");
                Assert(cph.Messages.Any(m => m.Contains("[1/2]")), "Question 1 posée");
                Assert(cph.Messages.Any(m => m.Contains("[2/2]")), "Question 2 posée");
                Assert(cph.Messages.Count(m => m.Contains("Temps écoulé")) == 2, "Les 2 questions doivent expirer");
            });

            RunTest("7. Redémarrage après arrêt", () =>
            {
                var (cph, start, stop) = CreateRig(qFile);
                bool stoppedFirst = false;
                cph.OnWait = ms =>
                {
                    if (!stoppedFirst && ms == 500)
                    {
                        stoppedFirst = true;
                        stop.Execute();
                    }
                };
                start.Execute();

                cph.OnWait = null;
                cph.Messages.Clear();
                cph.ActionsRun.Clear();
                start.Execute();

                Assert(!cph.GetGlobalVar<bool>("Quizz_IsActive"), "Quizz_IsActive doit être false après la 2e session");
                Assert(!cph.GetGlobalVar<bool>("Quizz_StopRequested"), "Quizz_StopRequested doit être false");
                Assert(cph.Messages.Any(m => m.Contains("[1/2]")), "Q1 posée dans la nouvelle session");
                Assert(cph.Messages.Any(m => m.Contains("[2/2]")), "Q2 posée dans la nouvelle session");
                Assert(cph.ActionsRun.Count(a => a == "QuizzTop") == 1, "QuizzTop appelé 1 fois dans la 2e session");
            });
        }
        finally
        {
            if (File.Exists(qFile))
                File.Delete(qFile);
        }

        Console.WriteLine();
        Console.WriteLine($"Résultat : {_passed} réussi(s), {_failed} échoué(s).");
        return _failed == 0 ? 0 : 1;
    }
}
