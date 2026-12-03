using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaRecurrencePolicyTests
    {
        [Fact]
        public void Same_acquired_family_arms_recurrence()
        {
            Assert.True(TraumaRecurrencePolicy.IsCompatible(
                TraumaCauseFamily.AcuteShock,
                TraumaCauseFamily.AcuteShock));
        }

        [Fact]
        public void Different_family_only_aggravates_current_episode()
        {
            Assert.False(TraumaRecurrencePolicy.IsCompatible(
                TraumaCauseFamily.AcuteShock,
                TraumaCauseFamily.SocialLoss));
        }

        [Fact]
        public void Innate_condition_never_arms_recurrence()
        {
            Assert.False(TraumaRecurrencePolicy.IsCompatible(
                TraumaCauseFamily.Innate,
                TraumaCauseFamily.Innate));
        }
    }
}
