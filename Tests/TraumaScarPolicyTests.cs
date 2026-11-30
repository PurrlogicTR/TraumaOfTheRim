using TraumaOfTheRim.Core;
using Xunit;

namespace TraumaOfTheRim.Tests
{
    public class TraumaScarPolicyTests
    {
        private const int SixDays = 6 * 60000;

        [Fact]
        public void First_episode_never_crystallizes()
        {
            Assert.False(CanCrystallize(recurrenceEligible: false, severeTicks: SixDays));
        }

        [Fact]
        public void Recurrent_episode_does_not_crystallize_before_six_severe_days()
        {
            Assert.False(CanCrystallize(recurrenceEligible: true, severeTicks: SixDays - 1));
        }

        [Fact]
        public void Recurrent_episode_crystallizes_after_six_severe_days()
        {
            Assert.True(CanCrystallize(recurrenceEligible: true, severeTicks: SixDays));
        }

        [Fact]
        public void Leaving_severe_stage_suspends_progress_without_resetting_it()
        {
            int result = AccumulateSevereTicks(current: 120000, isSevere: false, delta: 2500);

            Assert.Equal(120000, result);
        }

        [Fact]
        public void Severe_stage_accumulates_elapsed_ticks()
        {
            int result = AccumulateSevereTicks(current: 120000, isSevere: true, delta: 2500);

            Assert.Equal(122500, result);
        }

        private static bool CanCrystallize(bool recurrenceEligible, int severeTicks)
            => TraumaScarPolicy.CanCrystallize(recurrenceEligible, severeTicks);

        private static int AccumulateSevereTicks(int current, bool isSevere, int delta)
            => TraumaScarPolicy.AccumulateSevereTicks(current, isSevere, delta);
    }
}
