using Xunit;

namespace ExcavationPlanner.Core.Tests
{
    public class MarkMemoryTests
    {
        private static readonly BlockBox Small = Make.Box(-1, 20, -1, 1, 30, 1);
        private static readonly BlockBox Large = Make.Box(-9, 20, -9, 9, 30, 9);
        private static readonly BlockBox Tall = Make.Box(-1, 20, -1, 1, 90, 1);

        private readonly MarkMemory memory = new();

        [Fact]
        public void KeepsOnlyTheLargerOfTwoNestedBoxes()
        {
            memory.Remember(1, Small);
            memory.Remember(1, Large);
            memory.Remember(1, Small);

            Assert.Equal(new[] { Large }, memory.Get(1));
        }

        [Fact]
        public void KeepsBoxesThatOnlyOverlap()
        {
            memory.Remember(1, Large);
            memory.Remember(1, Tall);

            Assert.Equal(new[] { Large, Tall }, memory.Get(1));
        }

        [Fact]
        public void ForgetsOnlyTheGivenDeposit()
        {
            memory.Remember(1, Small);
            memory.Remember(2, Large);

            memory.Forget(1);

            Assert.Empty(memory.Get(1));
            Assert.Equal(new[] { Large }, memory.Get(2));
        }
    }
}
