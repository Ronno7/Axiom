using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>The panel's lights: throttle bar 1-8, LINK SLOW FAST PROX EMP 9-13, shield 14-16.</summary>
    public sealed class CockpitLightsTests
    {
        [Test]
        public void AtCruiseTheMarkerSitsBesideTheKnobAndTheShieldIsFull()
        {
            Assert.That(CockpitLights.Frame(0.5f, null, Vector2.zero, false, false, 3, 3), Is.EqualTo("....L...C....CCC"));
        }

        [Test]
        public void ASlowZoneLightsItsBandAndSlow()
        {
            // The band covers the bottom quarter of the bar: lights 1 and 2, as the LCD's bar draws it.
            Assert.That(CockpitLights.Frame(0.1f, ThrottleZone.Kind.Slow, new Vector2(0f, 0.25f), false, false, 3, 3),
                Is.EqualTo("LC......CC...CCC"));
            Assert.That(CockpitLights.Frame(0.9f, ThrottleZone.Kind.Fast, new Vector2(0.75f, 1f), false, false, 3, 3),
                Is.EqualTo("......CLC.C..CCC"));
        }

        [Test]
        public void DangerIsEmberAndTheLastShieldCellToo()
        {
            Assert.That(CockpitLights.Frame(1f, null, Vector2.zero, true, true, 1, 3), Is.EqualTo(".......LC..ECE.."));
        }

        [Test]
        public void TheShieldShowsAtMostItsThreeLights()
        {
            Assert.That(CockpitLights.Frame(0f, null, Vector2.zero, false, false, 4, 5).Substring(CockpitLights.Shield),
                Is.EqualTo("CCC"));
            Assert.That(CockpitLights.Frame(0f, null, Vector2.zero, false, false, 0, 3).Substring(CockpitLights.Shield),
                Is.EqualTo("..."));
        }

        [Test]
        public void TheLightMessageCarriesSixteenKnownCodes()
        {
            Assert.That(ControllerProtocol.FormatLights("CLEX"), Is.EqualTo(ControllerProtocol.Frame("LI,CLE.............")));
            Assert.That(ControllerProtocol.FormatLights(null), Is.EqualTo(ControllerProtocol.Frame("LI,................")));
        }
    }
}
