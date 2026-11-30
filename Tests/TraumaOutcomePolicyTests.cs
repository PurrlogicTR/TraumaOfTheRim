using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaOutcomePolicyTests
    {
        [Theory]
        [InlineData(0.12f, 0.6667f)]
        [InlineData(0.80f, 0.80f)]
        [InlineData(1.00f, 0.90f)]
        public void Positive_outcomes_remain_the_majority(float configured, float expected)
        {
            Assert.Equal(expected, NormalizePositiveChance(configured), precision: 3);
        }

        private static float NormalizePositiveChance(float configured)
            => TraumaOutcomePolicy.NormalizePositiveChance(configured);
    }
}
