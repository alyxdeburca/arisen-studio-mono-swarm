using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ArisenStudio.Controls;

namespace ArisenStudio.Shell
{
    /// <summary>
    /// The ribbon replacement (S6): fills an ActionStrip with the commands of the old Home and Tools ribbon pages and the
    /// caption bar, using stock ToolStrip buttons and drop-down menus. Each old ribbon group becomes one drop-down on the
    /// strip, except Connection, whose two commands are plain buttons. Items carry the old control name as their Name
    /// (RibbonCommandIds). A click raises CommandInvoked; this class does nothing else with a command. UI thread only.
    /// Placeholder: no icons (the old ribbon had large icons; they are left for the design pass, D7/D8).
    /// </summary>
    internal sealed class RibbonBar
    {
        private readonly ActionStrip _strip;
        private readonly Dictionary<string, ToolStripItem> _items = new Dictionary<string, ToolStripItem>();
        // The Tools tab commands (old RibbonPageTools groups, MainWindow.Designer.cs:7480-7499): direct buttons, except the
        // webMAN Power and Games and the XBDM Power, which are drop-downs. Their enable and visible states are set in ApplyConsoleState.
        private readonly ToolStripItem[] _psTools;
        private readonly ToolStripItem[] _xboxTools;
        private readonly ToolStripItem[] _webManItems;
        private readonly ToolStripItem[] _xbdmItems;
        private Control _moddingGroup;
        private Control _webManGroup;
        private Control _xbdmGroup;
        private readonly RibbonHost _host;
        private ToolStrip _group;

        /// <summary>The stock strip: every command in one row (no tab pages). Kept for callers that have only a strip.</summary>
        public RibbonBar(ActionStrip strip) : this(strip, null)
        {
        }

        /// <summary>The ribbon of the main window: commands go into the host's tab groups, header buttons into its header strip.</summary>
        public RibbonBar(RibbonHost host) : this(host == null ? null : host.HeaderStrip, host)
        {
        }

        private RibbonBar(ActionStrip strip, RibbonHost host)
        {
            if (strip == null)
            {
                throw new ArgumentNullException("strip");
            }
            _strip = strip;
            _host = host;
            _group = _strip;

            if (_host == null)
            {
                // Large icons over captions, as the Windows ribbon (windows-readme-dashboard.png). Set on the strip itself, so the
                // ActionStrip class (Controls, not this area) is not changed. With a host the group strips carry this size.
                _strip.ImageScalingSize = new Size(32, 32);
            }

            // Home > Connection
            _group = Group(RibbonHost.HomeTab, "Connection");
            AddButton(RibbonCommandIds.ConnectConsole, "Connect Console", ActionAlign.Left);
            ToolStripButton disconnect = AddButton(RibbonCommandIds.DisconnectConsole, "Disconnect Console", ActionAlign.Left);
            disconnect.Enabled = false; // the designer default (Enabled = false); SetConnected changes it
            if (_host == null)
            {
                _ = _strip.Items.Add(new ToolStripSeparator());
            }

            // Home > Console Profiles
            // Direct buttons, as the old Home tab (MainWindow.Designer.cs RibbonGroupConnsoleProfiles and RibbonGroupQuickSettings).
            _group = Group(RibbonHost.HomeTab, "Console Profiles");
            AddButton(RibbonCommandIds.AddNewProfile, "Add New Profile", ActionAlign.Left);
            AddButton(RibbonCommandIds.ScanXboxConsoles, "Scan Xbox Consoles", ActionAlign.Left);
            AddButton(RibbonCommandIds.EditProfiles, "Edit Profiles", ActionAlign.Left);
            AddButton(RibbonCommandIds.ChangeProfile, "Change Profile", ActionAlign.Left);

            // Home > Quick Settings
            _group = Group(RibbonHost.HomeTab, "Quick Settings");
            AddButton(RibbonCommandIds.HowToGuides, "How-To Guides", ActionAlign.Left);
            AddButton(RibbonCommandIds.SetupWizard, "Setup Wizard", ActionAlign.Left);
            AddButton(RibbonCommandIds.DownloadsFolder, "Downloads Folder", ActionAlign.Left);
            AddCheckButton(RibbonCommandIds.DiscordPresence, "Discord Presence");
            AddCheckButton(RibbonCommandIds.InstallModsToUsb, "Install Mods to USB");
            AddButton(RibbonCommandIds.AdvancedSettings, "Advanced Settings", ActionAlign.Left);

            // Tools > Modding Tools
            // Direct buttons, as the old Tools tab (MainWindow.Designer.cs:7480-7488, RibbonGroupModdingTools.ItemLinks).
            _group = Group(RibbonHost.ToolsTab, "Modding Tools");
            _moddingGroup = GroupPanel();
            ToolStripButton psUpdates = AddButton(RibbonCommandIds.ToolsPsGameUpdates, "Game Updates", ActionAlign.Left);
            ToolStripButton psBackup = AddButton(RibbonCommandIds.ToolsPsBackupFilesManager, "Backup Files Managers", ActionAlign.Left);
            ToolStripButton psPackage = AddButton(RibbonCommandIds.ToolsPsPackageManager, "Package Manager", ActionAlign.Left);
            ToolStripButton psConsole = AddButton(RibbonCommandIds.ToolsPsConsoleManager, "Console Manager", ActionAlign.Left);
            ToolStripButton psRegions = AddButton(RibbonCommandIds.ToolsPsGameRegions, "Game Regions", ActionAlign.Left);
            ToolStripButton psBoot = AddButton(RibbonCommandIds.ToolsPsBootPluginsEditor, "Boot Plugins Editor", ActionAlign.Left);
            ToolStripButton xResigner = AddButton(RibbonCommandIds.ToolsXboxGameSaveResigner, "Game Save Resigner", ActionAlign.Left);
            ToolStripButton xHdKey = AddButton(RibbonCommandIds.ToolsXboxHdKey, "Xbox HD Key", ActionAlign.Left);
            ToolStripButton xLauncher = AddButton(RibbonCommandIds.ToolsXboxGamesLauncher, "Games Launcher", ActionAlign.Left);
            ToolStripButton xModules = AddButton(RibbonCommandIds.ToolsXboxModuleLoader, "Module Loader", ActionAlign.Left);
            ToolStripButton xXuid = AddButton(RibbonCommandIds.ToolsXboxXuidSpoofer, "XUID Spoofer", ActionAlign.Left);
            ToolStripButton xDash = AddButton(RibbonCommandIds.ToolsXboxDashlaunchEditor, "Dashlaunch Editor", ActionAlign.Left);
            _psTools = new ToolStripItem[] { psUpdates, psBackup, psPackage, psConsole, psRegions, psBoot };
            _xboxTools = new ToolStripItem[] { xResigner, xHdKey, xLauncher, xModules, xXuid, xDash };

            // Tools > webMAN Commands
            _group = Group(RibbonHost.ToolsTab, "webMAN Commands");
            _webManGroup = GroupPanel();
            ToolStripDropDownButton psPower = AddMenu(RibbonCommandIds.ToolsPsPower, "Power");
            _ = AddItem(psPower, RibbonCommandIds.ToolsPsPowerShutdown, "Shutdown", false);
            _ = AddItem(psPower, RibbonCommandIds.ToolsPsPowerRestart, "Restart", false);
            _ = psPower.DropDownItems.Add(new ToolStripSeparator()); // the old menu starts a group before Soft Reboot
            _ = AddItem(psPower, RibbonCommandIds.ToolsPsPowerSoftReboot, "Soft Reboot", false);
            _ = AddItem(psPower, RibbonCommandIds.ToolsPsPowerHardReboot, "Hard Reboot", false);
            _ = AddItem(psPower, RibbonCommandIds.ToolsPsPowerQuickReboot, "Quick Reboot", false);
            ToolStripDropDownButton psGames = AddMenu(RibbonCommandIds.ToolsPsGames, "Games");
            _ = AddItem(psGames, RibbonCommandIds.ToolsPsGamesOpenGui, "Launcher (GUI)", false);
            _ = psGames.DropDownItems.Add(new ToolStripSeparator()); // Q-052: separator before Mount BD
            _ = AddItem(psGames, RibbonCommandIds.ToolsPsGamesMountBd, "Mount BD", false);
            _ = AddItem(psGames, RibbonCommandIds.ToolsPsGamesMountIso, "Mount ISO", false);
            _ = AddItem(psGames, RibbonCommandIds.ToolsPsGamesMountPsn, "Mount PSN", false);
            _ = AddItem(psGames, RibbonCommandIds.ToolsPsGamesUnmount, "Unmount", false);
            _ = psGames.DropDownItems.Add(new ToolStripSeparator()); // Q-052: separator before Launch
            _ = AddItem(psGames, RibbonCommandIds.ToolsPsGamesLaunchGame, "Launch", false);
            // The old caption was misspelt "Sceenshot Tool".
            ToolStripButton psScreenshot = AddButton(RibbonCommandIds.ToolsPsScreenshot, "Screenshot Tool", ActionAlign.Left);
            ToolStripButton psNotify = AddButton(RibbonCommandIds.ToolsPsNotifyMessage, "Notify Message", ActionAlign.Left);
            ToolStripButton psVirtual = AddButton(RibbonCommandIds.ToolsPsVirtualController, "Virtual Controller", ActionAlign.Left);
            _webManItems = new ToolStripItem[] { psPower, psGames, psScreenshot, psNotify, psVirtual };

            // Tools > XBDM Commands
            _group = Group(RibbonHost.ToolsTab, "XBDM Commands");
            _xbdmGroup = GroupPanel();
            ToolStripDropDownButton xPower = AddMenu(RibbonCommandIds.ToolsXboxPower, "Power");
            _ = AddItem(xPower, RibbonCommandIds.ToolsXboxPowerShutdown, "Shutdown", false);
            _ = AddItem(xPower, RibbonCommandIds.ToolsXboxPowerSoftReboot, "Soft Reboot", false);
            _ = AddItem(xPower, RibbonCommandIds.ToolsXboxPowerHardReboot, "Hard Reboot", false);
            ToolStripButton xTake = AddButton(RibbonCommandIds.ToolsXboxTakeScreenshot, "Take Screenshot", ActionAlign.Left);
            ToolStripButton xNeighborhood = AddButton(RibbonCommandIds.ToolsXboxNeighborhoodEditor, "Neighborhood Editor", ActionAlign.Left);
            ToolStripButton xNotify = AddButton(RibbonCommandIds.ToolsXboxNotifyMessage, "Notify Message", ActionAlign.Left);
            _xbdmItems = new ToolStripItem[] { xPower, xTake, xNeighborhood, xNotify };

            // Home > Help
            _group = Group(RibbonHost.HomeTab, "Help");
            AddButton(RibbonCommandIds.About, "About", ActionAlign.Left);
            AddButton(RibbonCommandIds.OpenLogFile, "Open Log File", ActionAlign.Left);
            AddButton(RibbonCommandIds.OpenLogFolder, "Open Log Folder", ActionAlign.Left);
            AddButton(RibbonCommandIds.RequestMods, "Request Mods", ActionAlign.Left);
            AddButton(RibbonCommandIds.SendFeedback, "Send Feedback", ActionAlign.Left);

            // Caption bar: right side of the strip. The update button starts hidden (MW1-027).
            _ = AddButton(RibbonCommandIds.HeaderDonate, "Support With a Donation", ActionAlign.Right);
            ToolStripButton update = AddButton(RibbonCommandIds.HeaderUpdate, "New Update Available", ActionAlign.Right);
            update.Visible = false;

            // Build-log check for the icons (CI reads stdout): how many ribbon buttons got an image, and which ids did not.
            int withIcon = 0;
            foreach (KeyValuePair<string, ToolStripItem> entry in _items)
            {
                if (entry.Value.Image != null)
                {
                    withIcon++;
                }
                else
                {
                    Console.WriteLine("RIBBON-NO-ICON " + entry.Key);
                }
            }
            Console.WriteLine("RIBBON-ICONS set=" + withIcon + " total=" + _items.Count);
        }

        /// <summary>
        /// Raised when a command item is clicked. Not raised for the drop-down buttons and sub-menus themselves.
        /// </summary>
        public event EventHandler<RibbonCommandEventArgs> CommandInvoked;

        /// <summary>
        /// Returns the strip item with the id (a RibbonCommandIds value), or null.
        /// </summary>
        public ToolStripItem Find(string id)
        {
            ToolStripItem item;
            return id != null && _items.TryGetValue(id, out item) ? item : null;
        }

        /// <summary>
        /// Sets an item's caption (the language hook). Returns false for an unknown id.
        /// </summary>
        public bool SetCaption(string id, string caption)
        {
            ToolStripItem item = Find(id);
            if (item == null)
            {
                return false;
            }
            item.Text = WrapCaption(caption);
            return true;
        }

        public bool SetEnabled(string id, bool enabled)
        {
            ToolStripItem item = Find(id);
            if (item == null)
            {
                return false;
            }
            item.Enabled = enabled;
            return true;
        }

        public bool SetVisible(string id, bool visible)
        {
            ToolStripItem item = Find(id);
            if (item == null)
            {
                return false;
            }
            item.Visible = visible;
            return true;
        }

        /// <summary>
        /// Sets a check item (Discord Presence, Install Mods to USB) without raising CommandInvoked. Returns false for
        /// an unknown id or an item that is not a check item.
        /// </summary>
        public bool SetChecked(string id, bool isChecked)
        {
            // Check items are buttons (Discord Presence, Install Mods to USB) or, for older callers, menu items.
            ToolStripItem item = Find(id);
            ToolStripButton button = item as ToolStripButton;
            if (button != null && button.CheckOnClick)
            {
                button.Checked = isChecked;
                return true;
            }
            ToolStripMenuItem menuItem = item as ToolStripMenuItem;
            if (menuItem == null || !menuItem.CheckOnClick)
            {
                return false;
            }
            menuItem.Checked = isChecked;
            return true;
        }

        /// <summary>
        /// Shows or hides the "New Update Available" button (old UpdateAvailable, MW1-027).
        /// </summary>
        public void SetUpdateAvailable(bool available)
        {
            _ = SetVisible(RibbonCommandIds.HeaderUpdate, available);
        }

        /// <summary>
        /// Connect shows "Reconnect Console" while connected and "Connect Console" otherwise; Disconnect is enabled only
        /// while connected (MainWindow.cs 1240-1241 and 1333-1334).
        /// </summary>
        public void SetConnected(bool connected)
        {
            _ = SetCaption(RibbonCommandIds.ConnectConsole, connected ? "Reconnect Console" : "Connect Console");
            _ = SetEnabled(RibbonCommandIds.DisconnectConsole, connected);
        }

        /// <summary>
        /// Shows and enables the platform tools the way the old EnableConsoleActions did (MW3-148): PS3 tools and the
        /// webMAN group for PS3, Xbox tools, the XBDM group and the Xbox scan command for Xbox 360, nothing extra for PS4.
        /// Tools need a connected console, except the Xbox Game Save Resigner. The Boot Plugins Editor also needs webMAN.
        /// A tools drop-down with no visible item is hidden (the old empty group stayed visible). The old code ran only
        /// in release builds; the strip does nothing until a host calls this. Does not touch the Connect and Disconnect
        /// buttons (use SetConnected). The flags come from RibbonConsoleStateTable.For. A null platform means there is no
        /// console profile: every console tool is hidden and disabled (the port used PS3 here before; see that table).
        /// </summary>
        public void ApplyConsoleState(Platform? platform, bool connected, bool webManInstalled)
        {
            RibbonConsoleState state = RibbonConsoleStateTable.For(platform, connected, webManInstalled);

            _ = SetVisible(RibbonCommandIds.ScanXboxConsoles, state.ScanXboxVisible);

            foreach (ToolStripItem item in _psTools)
            {
                item.Visible = RibbonConsoleStateTable.ToolVisible(state.ModdingMenuVisible, state.PsToolsVisible);
                item.Enabled = state.PsToolsEnabled;
            }
            _items[RibbonCommandIds.ToolsPsBootPluginsEditor].Enabled = state.BootPluginsEnabled;

            foreach (ToolStripItem item in _xboxTools)
            {
                item.Visible = RibbonConsoleStateTable.ToolVisible(state.ModdingMenuVisible, state.XboxToolsVisible);
                item.Enabled = state.XboxToolsEnabled;
            }
            // Game Save Resigner works offline.
            _items[RibbonCommandIds.ToolsXboxGameSaveResigner].Enabled = state.GameSaveResignerEnabled;

            foreach (ToolStripItem item in _webManItems)
            {
                item.Visible = state.WebManVisible;
                item.Enabled = state.WebManEnabled;
            }

            foreach (ToolStripItem item in _xbdmItems)
            {
                item.Visible = state.XbdmVisible;
                item.Enabled = state.XbdmEnabled;
            }

            // The group boxes show and hide with their section, as the old drop-downs did (MainWindow.Designer.cs:10302-10345).
            SetGroupVisible(_moddingGroup, state.ModdingMenuVisible);
            SetGroupVisible(_webManGroup, state.WebManVisible);
            SetGroupVisible(_xbdmGroup, state.XbdmVisible);
        }

        /// <summary>The group box that holds the current group strip (host mode only; null with the stock strip).</summary>
        private Control GroupPanel()
        {
            return _host != null && _group != null ? _group.Parent : null;
        }

        private static void SetGroupVisible(Control group, bool visible)
        {
            if (group != null)
            {
                group.Visible = visible;
            }
        }

        // Splits a caption of more than 10 characters onto two lines at the space nearest the middle ("Connect" / "Console"), so
        // the buttons are narrower and the groups fit one row (Windows: the caption sits under the icon in two lines).
        private static string WrapCaption(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= 10)
            {
                return text;
            }

            int middle = text.Length / 2;
            int best = -1;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ' && (best < 0 || Math.Abs(i - middle) < Math.Abs(best - middle)))
                {
                    best = i;
                }
            }

            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        private ToolStripButton AddButton(string id, string text, ActionAlign align)
        {
            // Ribbon look (Windows: integration/visual-guide/windows-readme-dashboard.png): a large icon over the caption.
            // A command without an icon keeps the caption alone (RibbonIcons.Get returns null). Header buttons (Right) go to
            // the header strip; the others go to the current group strip (or the stock strip when there is no host).
            ToolStripButton button = new ToolStripButton
            {
                Name = id,
                // Group commands wrap onto two lines under the icon; header buttons stay on one line (Windows: "Support With a Donation").
                Text = align == ActionAlign.Left ? WrapCaption(text) : text,
                Image = RibbonIcons.Get(id),
                // Tighter than the stock padding, so the four Home groups fit one row at 1288 px (CI run 14 wrapped the Help group).
                Margin = new Padding(0),
                Padding = new Padding(2, 0, 2, 0),
                Alignment = align == ActionAlign.Left ? ToolStripItemAlignment.Left : ToolStripItemAlignment.Right
            };
            button.DisplayStyle = button.Image != null ? ToolStripItemDisplayStyle.ImageAndText : ToolStripItemDisplayStyle.Text;
            button.TextImageRelation = TextImageRelation.ImageAboveText;
            // The 32 px icon is drawn at its own size above the caption (no scaling to the strip's size).
            button.ImageScaling = ToolStripItemImageScaling.None;
            button.Click += OnItemClick;
            ToolStrip target = align == ActionAlign.Right ? _strip : (_group ?? _strip);
            _ = target.Items.Add(button);
            _items[id] = button;
            return button;
        }

        /// <summary>A large button that stays pressed while its setting is on (Discord Presence, Install Mods to USB).</summary>
        private ToolStripButton AddCheckButton(string id, string text)
        {
            ToolStripButton button = AddButton(id, text, ActionAlign.Left);
            button.CheckOnClick = true;
            return button;
        }

        private ToolStripDropDownButton AddMenu(string id, string text)
        {
            ToolStripDropDownButton menu = new ToolStripDropDownButton
            {
                Name = id,
                Text = text,
                DisplayStyle = ToolStripItemDisplayStyle.Text,
                Alignment = ToolStripItemAlignment.Left
            };
            Image icon = RibbonIcons.Get(id);
            if (icon != null)
            {
                menu.Image = icon;
                menu.DisplayStyle = ToolStripItemDisplayStyle.ImageAndText;
                menu.TextImageRelation = TextImageRelation.ImageAboveText;
            }
            ToolStrip target = _group ?? _strip;
            _ = target.Items.Add(menu);
            _items[id] = menu;
            return menu;
        }

        /// <summary>The strip for a group of a tab: the host's group strip, or the stock strip when there is no host.</summary>
        private ToolStrip Group(string tab, string caption)
        {
            if (_host == null)
            {
                return _strip;
            }

            return _host.AddGroup(tab, caption) ?? _strip;
        }

        private ToolStripMenuItem AddSubMenu(ToolStripDropDownItem parent, string id, string text)
        {
            ToolStripMenuItem item = new ToolStripMenuItem { Name = id, Text = text };
            _ = parent.DropDownItems.Add(item);
            _items[id] = item;
            return item;
        }

        private ToolStripMenuItem AddItem(ToolStripDropDownItem parent, string id, string text, bool isCheck)
        {
            ToolStripMenuItem item = new ToolStripMenuItem { Name = id, Text = text, CheckOnClick = isCheck };
            item.Click += OnItemClick;
            _ = parent.DropDownItems.Add(item);
            _items[id] = item;
            return item;
        }

        private void OnItemClick(object sender, EventArgs e)
        {
            ToolStripItem item = sender as ToolStripItem;
            if (item == null)
            {
                return;
            }
            ToolStripButton button = item as ToolStripButton;
            ToolStripMenuItem menuItem = item as ToolStripMenuItem;
            bool isCheck = (button != null && button.CheckOnClick) || (menuItem != null && menuItem.CheckOnClick);
            bool isChecked = button != null ? button.Checked : menuItem != null && menuItem.Checked;
            EventHandler<RibbonCommandEventArgs> handler = CommandInvoked;
            if (handler != null)
            {
                // CheckOnClick has already toggled Checked when Click is raised.
                handler(this, new RibbonCommandEventArgs(item.Name, item.Text, isCheck, isCheck && isChecked));
            }
        }
    }
}
