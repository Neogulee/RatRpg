using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RatRpg.Core;

namespace RatRpg.Sim
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    public sealed class AssertFailed : Exception { public AssertFailed(string m) : base(m) { } }

    public static class A
    {
        public static void True(bool c, string msg = "expected true") { if (!c) throw new AssertFailed(msg); }
        public static void Eq<T>(T expected, T actual, string msg = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new AssertFailed($"{msg} expected <{expected}> but was <{actual}>");
        }
        public static void Near(double expected, double actual, double tol, string msg = "")
        {
            if (Math.Abs(expected - actual) > tol) throw new AssertFailed($"{msg} expected {expected}±{tol} but was {actual}");
        }
    }

    /// <summary>Tiny dependency-free test runner (NuGet is not available in every environment).</summary>
    public static partial class TestRunner
    {
        public static int RunAll()
        {
            var methods = typeof(TestRunner).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Where(m => m.GetCustomAttribute<TestAttribute>() != null)
                .OrderBy(m => m.DeclaringType.Name + "." + m.Name)
                .ToList();
            // RATRPG_TEST=<part of Class.Method>: run only the tests whose name contains it (for working on one test)
            string only = Environment.GetEnvironmentVariable("RATRPG_TEST");
            if (!string.IsNullOrEmpty(only))
                methods = methods.Where(m => (m.DeclaringType.Name + "." + m.Name).IndexOf(only, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            int pass = 0, fail = 0;
            foreach (var m in methods)
            {
                var snapshot = BalanceSnapshot.Take();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    m.Invoke(null, null);
                    pass++;
                    Console.WriteLine($"  PASS {m.DeclaringType.Name}.{m.Name} ({sw.ElapsedMilliseconds}ms)");
                }
                catch (TargetInvocationException e)
                {
                    fail++;
                    Console.WriteLine($"  FAIL {m.DeclaringType.Name}.{m.Name}: {e.InnerException?.Message}");
                    Console.WriteLine(e.InnerException?.StackTrace?.Split('\n').FirstOrDefault());
                }
                finally { snapshot.Restore(); }
            }
            Console.WriteLine($"{pass} passed, {fail} failed");
            return fail == 0 ? 0 : 1;
        }
    }

    /// <summary>Tests may tweak Balance; restore afterwards.</summary>
    public sealed class BalanceSnapshot
    {
        private readonly Dictionary<FieldInfo, object> _values = new Dictionary<FieldInfo, object>();

        public static BalanceSnapshot Take()
        {
            var s = new BalanceSnapshot();
            foreach (var f in typeof(Balance).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var v = f.GetValue(null);
                s._values[f] = v is Array arr ? arr.Clone() : v;
            }
            return s;
        }

        public void Restore() { foreach (var kv in _values) kv.Key.SetValue(null, kv.Value is Array arr ? arr.Clone() : kv.Value); }
    }
}
