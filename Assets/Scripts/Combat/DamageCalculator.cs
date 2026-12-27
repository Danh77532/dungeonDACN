using UnityEngine;

public static class DamageCalculator
{
    public static int CalculateDamage(float baseDamage, float percentMaxHp, float targetMaxHp, float difficultyMultiplier)
    {
        // Chi nhan he so kho vao phan co dinh. Lam tron mot lan sau khi cong.
        return Mathf.Max(1, Mathf.RoundToInt(baseDamage * difficultyMultiplier + targetMaxHp * percentMaxHp));
    }
}
