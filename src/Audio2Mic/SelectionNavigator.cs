namespace Audio2Mic;

internal static class SelectionNavigator
{
    internal static int Wrap(int current, int delta, int count)
    {
        if (count <= 0)
            return -1;
        return ((current + delta) % count + count) % count;
    }
}
