using System.Reflection;

namespace Rocli.Tests;

[AttributeUsage(AttributeTargets.Method)]
public sealed class TestAttribute : Attribute;

internal static class Check
{
    public static void True(bool condition, string what = "condition")
    {
        if (!condition)
        {
            throw new InvalidOperationException("Expected true: " + what);
        }
    }

    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"Expected <{expected}> but was <{actual}>");
        }
    }

    public static void Contains(string part, string text) => True(text.Contains(part, StringComparison.Ordinal), $"'{part}' in:\n{text}");

    public static async Task<T> ThrowsAsync<T>(Func<Task> action)
        where T : Exception
    {
        try
        {
            await action();
        }
        catch (T ex)
        {
            return ex;
        }

        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}

/// <summary>Finds every [Test] method and runs it. Exit code 1 if any fails or none are found.</summary>
internal static class Runner
{
    private static async Task<int> Main()
    {
        var tests = typeof(Runner).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            .Where(m => m.GetCustomAttribute<TestAttribute>() is not null)
            .OrderBy(m => m.DeclaringType!.Name, StringComparer.Ordinal).ThenBy(m => m.Name, StringComparer.Ordinal)
            .ToList();
        var failed = 0;
        foreach (var test in tests)
        {
            var name = $"{test.DeclaringType!.Name}.{test.Name}";
            var instance = Activator.CreateInstance(test.DeclaringType)!;
            try
            {
                if (test.Invoke(instance, null) is Task task)
                {
                    await task.WaitAsync(TimeSpan.FromSeconds(60));
                }

                Console.WriteLine("PASS " + name);
            }
            catch (Exception ex)
            {
                failed++;
                Console.WriteLine($"FAIL {name}\n     {(ex as TargetInvocationException)?.InnerException?.Message ?? ex.Message}");
            }
            finally
            {
                (instance as IDisposable)?.Dispose();
            }
        }

        Console.WriteLine($"\n{tests.Count} tests, {tests.Count - failed} passed, {failed} failed");
        return failed > 0 || tests.Count == 0 ? 1 : 0;
    }
}
