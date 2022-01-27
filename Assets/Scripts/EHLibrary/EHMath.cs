

public class EHMath
{
    // Similar to using modulo, but this value will always return a positive value
    public static int Mod(int x, int m)
    {
        return (x % m + m) % m;
    }
}
