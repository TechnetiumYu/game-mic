namespace Audio2Mic;

internal static class VolumeMath
{
    internal const float MinimumDb = -40F;
    internal const float MaximumDb = 0F;
    internal const float StepDb = 0.5F;

    internal static float ClampDb(float value) => Math.Clamp(value, MinimumDb, MaximumDb);

    internal static float DbToLinear(float db)
    {
        db = ClampDb(db);
        return (float)Math.Pow(10, db / 20.0);
    }

    internal static int DbToSlider(float db) => (int)Math.Round(ClampDb(db) / StepDb);
    internal static float SliderToDb(int value) => ClampDb(value * StepDb);
}
