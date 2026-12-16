using System;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.UI;
using LemonUI;
using LemonUI.Menus;
using SAFR.Core;

namespace SAFR
{
    public sealed class EntryPoint : Script
    {
        private readonly ObjectPool _uiPool;
        private readonly NativeMenu _mainMenu;

        public EntryPoint()
        {
            Interval = 0;

            SAFRPaths.EnsureDirectories();

            _uiPool = new ObjectPool();
            _mainMenu = new NativeMenu("SAFR", "STANDALONE FIRST RESPONSE");

            var dutyItem = new NativeItem("Go On Duty", "Start a patrol shift.");
            dutyItem.Activated += (sender, args) =>
                Screen.ShowSubtitle("~b~SAFR~s~: Duty module is not implemented yet.", 3500);

            var characterItem = new NativeItem("Character", "Select or manage one of your four characters.");
            characterItem.Activated += (sender, args) =>
                Screen.ShowSubtitle("~b~SAFR~s~: Character system is not implemented yet.", 3500);

            var settingsItem = new NativeItem("Settings", "Configure SAFR.");
            settingsItem.Activated += (sender, args) =>
                Screen.ShowSubtitle("~b~SAFR~s~: Settings menu is not implemented yet.", 3500);

            _mainMenu.Add(dutyItem);
            _mainMenu.Add(characterItem);
            _mainMenu.Add(settingsItem);

            _uiPool.Add(_mainMenu);

            Tick += OnTick;
            KeyDown += OnKeyDown;
            Aborted += OnAborted;

            SAFRLogger.Info("SAFR bootstrap initialized.");
        }

        private void OnTick(object sender, EventArgs e)
        {
            _uiPool.Process();
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.F10)
                return;

            _mainMenu.Visible = !_mainMenu.Visible;
        }

        private void OnAborted(object sender, EventArgs e)
        {
            _uiPool.HideAll();
            SAFRLogger.Info("SAFR script aborted.");
        }
    }
}
