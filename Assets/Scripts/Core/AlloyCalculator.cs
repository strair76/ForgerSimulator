using UnityEngine;

public static class AlloyCalculator
{
    public static float GetMetalMeltingTemp(MetalType metal) => metal switch
    {
        MetalType.Silver    => 960f,
        MetalType.Steel     => 1420f,
        MetalType.Iron      => 1540f,
        MetalType.Meteorite => 1660f,
        _                   => 1400f
    };

    
    public static float CalculateAlloyMeltingTemp(MetalType first, MetalType second)
    {
        if (first == second)
            return GetMetalMeltingTemp(first);

        float average = (GetMetalMeltingTemp(first) + GetMetalMeltingTemp(second)) * 0.5f;
        return average - 50f;
    }

    
    public static float CalculateAlloyForgingTemp(MetalType first, MetalType second)
    {
        float meltTemp = CalculateAlloyMeltingTemp(first, second);
        return Mathf.Round(meltTemp * 0.75f / 10f) * 10f;
    }
}