namespace EagleEye.Core.Tests;

internal static class Assert
{
    public static void Equal<T>(T expected, T actual, string? what = null)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new Exception($"{what ?? "value"}: expected <{expected}>, got <{actual}>");
    }

    public static void True(bool condition, string what)
    {
        if (!condition) throw new Exception(what);
    }

    public static void Null(object? value, string? what = null)
    {
        if (value is not null) throw new Exception($"{what ?? "value"}: expected null, got <{value}>");
    }
}
