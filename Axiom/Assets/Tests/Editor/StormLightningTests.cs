using GeometricFlight.Presentation;
using NUnit.Framework;

namespace GeometricFlight.Tests
{
    public sealed class StormLightningTests
    {
        [Test]
        public void EveryBurstFlashesAtOnceStaysWithinFullAndIsDarkWithinASecond()
        {
            for (int pattern = 0; pattern < StormLightning.Patterns; pattern++)
            {
                Assert.That(StormLightning.Brightness(pattern, 0f), Is.GreaterThan(0.5f), "a strike shows at once");
                for (float t = 0f; t < 1f; t += 0.01f)
                    Assert.That(StormLightning.Brightness(pattern, t), Is.InRange(0f, 1f));
                Assert.That(StormLightning.Brightness(pattern, 1f), Is.Zero, "dark again within a second");
                Assert.That(StormLightning.Brightness(pattern, -0.1f), Is.Zero, "nothing before the strike");
            }
        }
    }
}
