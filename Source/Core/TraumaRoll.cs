namespace TraumaOfTheRim.Core
{
    public static class TraumaRoll
    {
        /// <summary>Virtue si le tirage est strictement inferieur a virtueChance, clampe dans [0, 1].</summary>
        public static TraumaPolarity Resolve(double virtueChance, IRandomSource rng)
        {
            double chance = Clamp01(virtueChance);
            return rng.NextDouble() < chance
                ? TraumaPolarity.Virtue
                : TraumaPolarity.Affliction;
        }

        private static double Clamp01(double value)
        {
            if (value < 0.0)
            {
                return 0.0;
            }

            if (value > 1.0)
            {
                return 1.0;
            }

            return value;
        }
    }
}
