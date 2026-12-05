using GeometricFlight.Input;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>
    /// Binds a HelpPanel.uxml instance: a page for each device (the cockpit, a controller, the keyboard) and one about
    /// the run, behind a row of tabs. Selecting a tab shows its page, so left and right page through on every device,
    /// and it opens on the device being flown. The title and pause menus each have one.
    /// </summary>
    public sealed class HelpPanel
    {
        public static readonly string[] Pages = { "cockpit", "controller", "keyboard", "run" };

        public VisualElement Root { get; }

        public HelpPanel(VisualElement root)
        {
            Root = root;
            foreach (string page in Pages)
            {
                Button tab = Tab(page);
                tab.RegisterCallback<FocusInEvent>(_ => Show(page));
                tab.clicked += () => Show(page);
            }
        }

        /// <summary>The page for the device in use: the cockpit while one is connected, a controller once it is the
        /// device in use, otherwise the keyboard.</summary>
        public static string DevicePage(bool cockpit, bool pad) => cockpit ? "cockpit" : pad ? "controller" : "keyboard";

        /// <summary>Shows the device's page and returns its tab, for the menu to focus.</summary>
        public VisualElement Open()
        {
            ControllerService cockpit = ControllerService.Current;
            string page = DevicePage(cockpit != null && cockpit.State.Connected, CombinedFlightInput.GamepadInUse);
            Show(page);
            return Tab(page);
        }

        public void Show(string page)
        {
            foreach (string each in Pages)
            {
                Root.Q("help-page-" + each).style.display = each == page ? DisplayStyle.Flex : DisplayStyle.None;
                Tab(each).EnableInClassList("help-tab--selected", each == page);
            }
        }

        private Button Tab(string page) => Root.Q<Button>("help-tab-" + page);
    }
}
