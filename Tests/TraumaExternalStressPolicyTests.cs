using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaExternalStressPolicyTests
    {
        [Theory]
        [InlineData(1.0f)]
        [InlineData(2.5f)]
        [InlineData(3.0f)]
        public void Stress_within_the_cap_is_fed_as_is(float days)
        {
            Assert.Equal(days, TraumaExternalStressPolicy.ClampDays(days), precision: 4);
        }

        [Theory]
        [InlineData(3.5f)]
        [InlineData(9999f)]
        [InlineData(float.PositiveInfinity)]
        public void One_call_never_feeds_more_than_the_cap(float days)
        {
            Assert.Equal(
                TraumaExternalStressPolicy.MaxDaysPerCall,
                TraumaExternalStressPolicy.ClampDays(days),
                precision: 4);
        }

        [Theory]
        [InlineData(0f)]
        [InlineData(-2f)]
        [InlineData(float.NaN)]
        [InlineData(float.NegativeInfinity)]
        public void Invalid_or_negative_stress_feeds_nothing(float days)
        {
            Assert.Equal(0f, TraumaExternalStressPolicy.ClampDays(days));
        }

        [Fact]
        public void One_call_stays_below_the_lowest_emergence_threshold()
        {
            // Seuil d'accumulation le plus bas des conditions (HediffDefs_Conditions.xml) : 6 jours.
            Assert.True(TraumaExternalStressPolicy.MaxDaysPerCall < 6f);
        }
    }
}
