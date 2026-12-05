using GeometricFlight.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace GeometricFlight.Tests
{
    /// <summary>The sub menus' layouts and the code that binds them agree.</summary>
    public sealed class SubMenuTests
    {
        private static VisualElement Load(string path) =>
            AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(path).Instantiate();

        [Test]
        public void EveryOptionsHintNamesASettingInTheLayout()
        {
            VisualElement options = Load("Assets/UI/OptionsPanel.uxml");
            foreach (var (name, _) in OptionsPanel.Hints)
                Assert.That(options.Q(name), Is.Not.Null, name);
            Assert.That(options.Q<Label>("options-hint"), Is.Not.Null);
        }

        [Test]
        public void EveryHelpPageHasItsTabAndHelpOpensOnTheDeviceInUse()
        {
            VisualElement help = Load("Assets/UI/HelpPanel.uxml");
            foreach (string page in HelpPanel.Pages)
            {
                Assert.That(help.Q<Button>("help-tab-" + page), Is.Not.Null, page);
                Assert.That(help.Q("help-page-" + page), Is.Not.Null, page);
            }
            Assert.That(HelpPanel.DevicePage(true, true), Is.EqualTo("cockpit"), "a connected cockpit first");
            Assert.That(HelpPanel.DevicePage(false, true), Is.EqualTo("controller"));
            Assert.That(HelpPanel.DevicePage(false, false), Is.EqualTo("keyboard"));
        }

        [Test]
        public void EverySettingFitsTheCockpitsLcdWithItsValue()
        {
            VisualElement options = Load("Assets/UI/OptionsPanel.uxml");
            foreach (var (field, lcd) in UiScreens.LcdNames)
            {
                VisualElement setting = options.Q(field);
                Assert.That(setting, Is.Not.Null, field);
                int value = setting is Slider ? " 100%".Length : " OFF".Length;
                Assert.That(2 + lcd.Length + value, Is.LessThanOrEqualTo(16), $"'{lcd}' leaves room for the arrow and its value");
            }
        }

        [Test]
        public void TheTitleFooterNamesTheControlsOfTheDeviceInUse()
        {
            Assert.That(MainMenu.Hints("cockpit"), Is.EqualTo(("FIRE", "STICK", "MOVE")), "the cockpit has no back control");
            Assert.That(MainMenu.Hints("controller"), Is.EqualTo(("A", "B", "BACK")));
            Assert.That(MainMenu.Hints("keyboard"), Is.EqualTo(("ENTER", "ESC", "BACK")));
        }
    }
}
