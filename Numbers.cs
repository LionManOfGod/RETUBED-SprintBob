internal static class Numbers
{
    internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
