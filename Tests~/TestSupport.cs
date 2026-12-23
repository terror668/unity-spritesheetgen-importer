using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using SpriteSheetGen.Importer.Parsing;

/// <summary>A console test runner: every public static method marked [Test] runs; a failing one fails the process.</summary>
static class Program
{
    static int Main(string[] args)
    {
        string filter = args.Length > 0 ? args[0] : null;
        var tests =
            from type in typeof(Program).Assembly.GetTypes()
            from method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
            where method.GetCustomAttribute<TestAttribute>() != null
            orderby method.Name
            select method;
        int passed = 0, failed = 0;
        var failedNames = new List<string>();
        foreach (MethodInfo method in tests)
        {
            string name = method.DeclaringType.Name + "." + method.Name;
            if (filter != null && !name.Contains(filter)) continue;
            try
            {
                method.Invoke(null, null);
                passed++;
                Console.WriteLine("  ok    " + name);
            }
            catch (Exception e)
            {
                Exception actual = e is TargetInvocationException && e.InnerException != null ? e.InnerException : e;
                failed++;
                failedNames.Add(name);
                Console.WriteLine("  FAIL  " + name + "\n        " + actual.GetType().Name + ": " + actual.Message);
            }
        }
        Console.WriteLine();
        Console.WriteLine(passed + " passed, " + failed + " failed, " + (passed + failed) + " total");
        return failed == 0 ? 0 : 1;
    }
}

[AttributeUsage(AttributeTargets.Method)]
sealed class TestAttribute : Attribute
{
}

static class Assert
{
    public static void True(bool condition, string message = "expected true")
    {
        if (!condition) throw new Exception(message);
    }

    public static void False(bool condition, string message = "expected false")
    {
        if (condition) throw new Exception(message);
    }

    public static void Equal<T>(T expected, T actual, string message = "")
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception((message == "" ? "" : message + ": ") + "expected " + expected + " but got " + actual);
    }

    public static void Contains(string part, string text)
    {
        if (text == null || !text.Contains(part)) throw new Exception("expected \"" + text + "\" to contain \"" + part + "\"");
    }

    public static T Throws<T>(Action action) where T : Exception
    {
        try
        {
            action();
        }
        catch (T e)
        {
            return e;
        }
        catch (Exception e)
        {
            throw new Exception("expected " + typeof(T).Name + " but got " + e.GetType().Name + ": " + e.Message);
        }
        throw new Exception("expected " + typeof(T).Name + " but nothing was thrown");
    }
}

static class Fixture
{
    static string root;

    /// <summary>The directory holding package.json, found by walking up from the test binary: no path is hard-coded.</summary>
    static string Root
    {
        get
        {
            if (root == null)
            {
                for (DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "package.json")))
                    {
                        root = dir.FullName;
                        break;
                    }
                }
                if (root == null) throw new Exception("package.json not found above " + AppContext.BaseDirectory);
            }
            return root;
        }
    }

    public static string Text(string name) => File.ReadAllText(Path.Combine(Root, "Tests~", "Fixtures", name));

    public static JsonValue Json(string name) => JsonParser.Parse(Text(name));
}
