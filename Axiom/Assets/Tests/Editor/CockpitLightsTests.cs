using GeometricFlight.Combat;
using GeometricFlight.Input;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>The panel's lights: throttle bar 1-8, ARM LOCK MISSILE PROX EMP 9-13, shield 14-16.</summary>
    public sealed class CockpitLightsTests
    {
        [Test]
        public void AtCruiseTheMarkerSitsBesideTheKnobAndTheShieldIsFull()
        {
            Assert.That(CockpitLights.Frame(0.5f, null, false, false, false, false, false, 3, 3), Is.EqualTo("....L........CCC"));
        }

        [Test]
        public void AThrottleZoneLightsItsBandOnTheBar()
        {
            // The band covers the bottom quarter of the bar: lights 1 and 2, as the LCD's bar draws it.
            Assert.That(CockpitLights.Frame(0.1f, new Vector2(0f, 0.25f), false, false, false, false, false, 3, 3),
                Is.EqualTo("LC...........CCC"));
            Assert.That(CockpitLights.Frame(0.9f, new Vector2(0.75f, 1f), false, false, false, false, false, 3, 3),
                Is.EqualTo("......CL.....CCC"));
        }

        [Test]
        public void ArmIsCyanLockEmberAndTheMissileWarningRed()
        {
            Assert.That(CockpitLights.Frame(0f, null, true, true, true, false, false, 3, 3), Is.EqualTo("L.......CER..CCC"));
        }

        [Test]
        public void AMissileLockHoldsTheLightAndAMissileFlashesIt()
        {
            Assert.That(CockpitLights.MissileLit(MissileThreat.None, 0.05f), Is.False);
            Assert.That(CockpitLights.MissileLit(MissileThreat.Locked, 0.05f), Is.True);
            Assert.That(CockpitLights.MissileLit(MissileThreat.Locked, 0.15f), Is.True, "steady");
            Assert.That(CockpitLights.MissileLit(MissileThreat.Launched, 0.05f), Is.True);
            Assert.That(CockpitLights.MissileLit(MissileThreat.Launched, 0.15f), Is.False, "flashing");
        }

        [Test]
        public void DangerIsEmberAndTheLastShieldCellToo()
        {
            Assert.That(CockpitLights.Frame(1f, null, false, false, false, true, true, 1, 3), Is.EqualTo(".......L...ECE.."));
        }

        [Test]
        public void TheShieldShowsAtMostItsThreeLights()
        {
            Assert.That(CockpitLights.Frame(0f, null, false, false, false, false, false, 4, 5).Substring(CockpitLights.Shield),
                Is.EqualTo("CCC"));
            Assert.That(CockpitLights.Frame(0f, null, false, false, false, false, false, 0, 3).Substring(CockpitLights.Shield),
                Is.EqualTo("..."));
        }

        [Test]
        public void TheLightMessageCarriesSixteenKnownCodes()
        {
            Assert.That(ControllerProtocol.FormatLights("CLERX"), Is.EqualTo(ControllerProtocol.Frame("LI,CLER............")));
            Assert.That(ControllerProtocol.FormatLights(null), Is.EqualTo(ControllerProtocol.Frame("LI,................")));
        }
    
        [Test]
        public void FlourishesPlayOverTheBarAndEnd()
        {
            char[] lights = CockpitLights.Frame(0f, null, false, false, false, false, false, 3, 3).ToCharArray();
            Assert.That(CockpitLights.Overlay(lights, CockpitLights.Flourish.Hit, 0.05f), Is.True);
            for (int i = 0; i < CockpitLights.BarLights; i++) Assert.That(lights[i], Is.EqualTo(ControllerProtocol.LightEmber), "a hit flashes the bar");
            Assert.That(lights[CockpitLights.Shield], Is.EqualTo(ControllerProtocol.LightCyan), "the warning and shield lights keep their reading");
            Assert.That(CockpitLights.Overlay(lights, CockpitLights.Flourish.Kill, 10f), Is.False, "it ends");
            char[] burst = CockpitLights.Frame(0f, null, false, false, false, false, false, 3, 3).ToCharArray();
            CockpitLights.Overlay(burst, CockpitLights.Flourish.Kill, 0.01f);
            Assert.That(burst[3], Is.EqualTo(ControllerProtocol.LightLight), "a kill starts in the middle");
        }
}
}
