using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace Traffic.Sim;

/// <summary>
/// Runs the NUnit tests of game/Assets/Tests/Core without Unity: Test, TestCase, TestCaseSource, SetUp and TearDown, which is all they use.
/// The assertions are NUnit's own.
/// </summary>
public static class Tests
{
    /// <param name="only">Run only tests whose name contains this, or null.</param>
    /// <returns>The number of failed tests.</returns>
    public static int Run(string only)
    {
        int passed = 0;
        var failed = new List<string>();
        var slow = new List<(double seconds, string name)>();
        var all = Stopwatch.StartNew();

        foreach (var type in typeof(Tests).Assembly.GetTypes().OrderBy(t => t.Name))
        {
            if (type.IsAbstract || !type.GetMethods().Any(IsTest)) continue;
            int good = 0, bad = 0;
            foreach (var method in type.GetMethods().Where(IsTest).OrderBy(m => m.MetadataToken))
                foreach (var arguments in Cases(type, method))
                {
                    string name = $"{type.Name}.{method.Name}" + (arguments.Length > 0 ? "(" + string.Join(", ", arguments.Select(a => a ?? "null")) + ")" : "");
                    if (only != null && name.IndexOf(only, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    var watch = Stopwatch.StartNew();
                    string problem = Try(type, method, arguments);
                    slow.Add((watch.Elapsed.TotalSeconds, name));
                    if (problem == null) { good++; continue; }
                    bad++;
                    failed.Add(name + "\n" + problem);
                }
            passed += good;
            if (good + bad > 0) Console.WriteLine($"{type.Name,-16} {good,4} passed{(bad > 0 ? $", {bad} FAILED" : "")}");
        }

        foreach (string problem in failed) Console.WriteLine("\nFAILED " + problem);
        Console.WriteLine($"\n{passed} passed, {failed.Count} failed in {all.Elapsed.TotalSeconds:0.0} s. Slowest: "
            + string.Join(", ", slow.OrderByDescending(s => s.seconds).Take(3).Select(s => $"{s.name} {s.seconds:0.00} s")));
        return failed.Count;
    }

    static bool IsTest(MethodInfo m) => m.IsDefined(typeof(TestAttribute)) || m.IsDefined(typeof(TestCaseAttribute)) || m.IsDefined(typeof(TestCaseSourceAttribute));

    static IEnumerable<object[]> Cases(Type type, MethodInfo method)
    {
        bool any = false;
        foreach (var one in method.GetCustomAttributes<TestCaseAttribute>()) { any = true; yield return Fit(method, one.Arguments); }
        foreach (var source in method.GetCustomAttributes<TestCaseSourceAttribute>())
        {
            any = true;
            var member = (source.SourceType ?? type).GetMember(source.SourceName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)[0];
            var values = member is FieldInfo f ? f.GetValue(null) : member is PropertyInfo p ? p.GetValue(null) : ((MethodInfo)member).Invoke(null, null);
            foreach (object value in (IEnumerable)values) yield return Fit(method, value as object[] ?? new[] { value });
        }
        if (!any) yield return Array.Empty<object>();
    }

    /// <summary>NUnit turns the 3 of a TestCase into the 3.0 a method asks for, so this has to as well.</summary>
    static object[] Fit(MethodInfo method, object[] arguments)
    {
        var parameters = method.GetParameters();
        var fitted = new object[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            object value = arguments[i];
            var wanted = parameters[i].ParameterType;
            fitted[i] = value == null || wanted.IsInstanceOfType(value) ? value : Convert.ChangeType(value, wanted);
        }
        return fitted;
    }

    /// <summary>Null if all went well, otherwise what went wrong.</summary>
    static string Try(Type type, MethodInfo method, object[] arguments)
    {
        object bench = Activator.CreateInstance(type);
        try
        {
            foreach (var m in type.GetMethods()) if (m.IsDefined(typeof(SetUpAttribute))) m.Invoke(bench, null);
            method.Invoke(bench, arguments);
            return null;
        }
        catch (TargetInvocationException e) when (e.InnerException is SuccessException) { return null; }
        catch (TargetInvocationException e)
        {
            string where = e.InnerException.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("Traffic.Tests"))?.Trim();
            return $"  {(e.InnerException is AssertionException ? "" : e.InnerException.GetType().Name + ": ")}{e.InnerException.Message.TrimEnd()}\n  {where}";
        }
        finally
        {
            foreach (var m in type.GetMethods()) if (m.IsDefined(typeof(TearDownAttribute))) m.Invoke(bench, null);
        }
    }
}
