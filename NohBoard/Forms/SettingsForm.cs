// ApexMovement, 2026-12-23: add Simplified Chinese control labels.
/*
Copyright (C) 2016 by Eric Bataille <e.c.p.bataille@gmail.com>

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/


namespace ThoNohT.NohBoard.Forms
{
    using System;
    using System.Windows.Forms;
    using Extra;
    using Hooking;
    using ThoNohT.NohBoard.Hooking.Interop;

    /// <summary>
    /// The settings form.
    /// </summary>
    public partial class SettingsForm : Form
    {
        /// <summary>
        /// Indicates whether the form is currently capturing the trap toggle key.
        /// </summary>
        private bool capturingKey = false;

        /// <summary>
        /// The keycode of the key to use for toggling traps.
        /// </summary>
        private int trapToggleKey;

        /// <summary>
        /// Initializes a new instance of the <see cref="SettingsForm" /> class.
        /// </summary>
        public SettingsForm()
        {
            this.InitializeComponent();
            if (Ui.Chinese)
            {
                this.TrapGroup.Text = "输入拦截";
                this.lblToggleKey.Text = "切换拦截的按键";
                this.chkTrapKeyboard.Text = "拦截键盘";
                this.chkTrapMouse.Text = "拦截鼠标";
                this.lblTrapping.Text = "启用拦截后，其他应用将无法收到相应设备的输入。";
                this.InputGroup.Text = "输入";
                this.lblPressHold.Text = "最短按键显示时间";
                this.chkMouseFromCenter.Text = "以屏幕中心为基准计算鼠标速度";
                this.lblScrollHold.Text = "滚轮显示时间";
                this.lblMouseSensititivy.Text = "鼠标灵敏度";
                this.OkButton.Text = "确定";
                this.CancelButton2.Text = "取消";
                this.CapitalizationGroup.Text = "键帽大小写";
                this.chkFollowShiftCapsSensitive.Text = "受 Caps Lock 影响的键";
                this.lblFollowShift.Text = "仍跟随 Shift 的按键";
                this.chkFollowShiftCapsInsensitive.Text = "不受 Caps Lock 影响的键";
                this.rdbAlwaysLower.Text = "始终显示小写";
                this.rdbAlwaysCaps.Text = "始终显示大写";
                this.rdbFollowKeystate.Text = "跟随 Caps Lock 和 Shift";
                this.GeneralGroup.Text = "常规";
                this.lblTitle.Text = "窗口标题";
                this.Text = "设置";
            }
        }

        /// <summary>
        /// Handles the loading of the settings form, all control values are set.
        /// </summary>
        private void SettingsForm_Load(object sender, System.EventArgs e)
        {
            this.udMouseSensitivity.Value = GlobalSettings.Settings.MouseSensitivity;
            this.udScrollHold.Value = GlobalSettings.Settings.ScrollHold;

            this.chkTrapKeyboard.Checked = GlobalSettings.Settings.TrapKeyboard;
            this.chkTrapMouse.Checked = GlobalSettings.Settings.TrapMouse;

            this.trapToggleKey = GlobalSettings.Settings.TrapToggleKeyCode;
            this.txtToggleKey.Text = ((Keys)this.trapToggleKey).ToString();

            switch (GlobalSettings.Settings.Capitalization)
            {
                case CapitalizationMethod.Capitalize:
                    this.rdbAlwaysCaps.Checked = true;
                    break;
                case CapitalizationMethod.Lowercase:
                    this.rdbAlwaysLower.Checked = true;
                    break;
                case CapitalizationMethod.FollowKeys:
                    this.rdbFollowKeystate.Checked = true;
                    break;
            }

            this.chkFollowShiftCapsInsensitive.Enabled = !this.rdbFollowKeystate.Checked;
            this.chkFollowShiftCapsSensitive.Enabled = !this.rdbFollowKeystate.Checked;
            this.chkFollowShiftCapsInsensitive.Checked = GlobalSettings.Settings.FollowShiftForCapsInsensitive;
            this.chkFollowShiftCapsSensitive.Checked = GlobalSettings.Settings.FollowShiftForCapsSensitive;

            this.chkMouseFromCenter.Checked = GlobalSettings.Settings.MouseFromCenter;

            this.txtTitle.Text = GlobalSettings.Settings.WindowTitle;

            this.udPressHold.Value = GlobalSettings.Settings.PressHold;

            this.SetToolTips();
        }

        /// <summary>
        /// Sets the tooltips for the settings controls.
        /// </summary>
        private void SetToolTips()
        {
            var nl = Environment.NewLine;

            var tooltip = new ToolTip();
            tooltip.SetToolTip(this.txtToggleKey, "Double click to change the toggle key for the mouse/keyboard trap.");

            tooltip.SetToolTip(
                this.udMouseSensitivity,
                "The sensitivity with which the mouse speed indicator reacts to mouse movement.");

            tooltip.SetToolTip(this.udScrollHold, "The time (in milliseconds) before a mouse scroll is released.");

            tooltip.SetToolTip(
                this.chkTrapKeyboard,
                "Check to let the keyboard be trapped by pressing the trap toggle key.");
            tooltip.SetToolTip(this.chkTrapMouse, "Check to let the mouse be trapped by pressing the trap toggle key.");

            tooltip.SetToolTip(
                this.rdbFollowKeystate,
                "Show capitalized letter when shift or caps is pressed, " + nl
                + "but normal letters when both or neither are pressed.");
            tooltip.SetToolTip(this.rdbAlwaysCaps, "Always show capitalized letters.");
            tooltip.SetToolTip(this.rdbAlwaysLower, "Always show lower-case letters.");

            tooltip.SetToolTip(this.chkFollowShiftCapsInsensitive,
                "When Always show capitalized or lower-case letters is selected, checking this means the shift " + nl +
                "key is still used to shift to the alternate text on the element, for all elements that are not " + nl +
                "sensitive to caps lock.");
            tooltip.SetToolTip(this.chkFollowShiftCapsSensitive,
                "When Always show capitalized or lower-case letters is selected, checking this means the shift " + nl +
                "key is still used to shift to the alternate text on the element, for all elements that are " + nl +
                "sensitive to caps lock.");

            tooltip.SetToolTip(
                this.chkMouseFromCenter,
                "Some games keep resetting the cursor position to the center of the screen. This setting uses " + nl +
                "this fact and compares the current mouse position to the center of the screen, rather than its " + nl +
                "last position.");

            tooltip.SetToolTip(
                this.txtTitle,
                "Fill in if you want a custom window title." + nl
                + "If left empty, the default window title of \"NohBoard + version number\" will be shown.");

            tooltip.SetToolTip(this.udPressHold, "TODO: Tooltip about holding presses.");
        }

        /// <summary>
        /// Handles clicking of the OK button, the new settings are applied and saved and the form is closed.
        /// </summary>
        private void OkButton_Click(object sender, System.EventArgs e)
        {
            // Apply the new settings.
            GlobalSettings.Settings.MouseSensitivity = (int)this.udMouseSensitivity.Value;
            GlobalSettings.Settings.ScrollHold = (int)this.udScrollHold.Value;

            GlobalSettings.Settings.TrapKeyboard = this.chkTrapKeyboard.Checked;
            GlobalSettings.Settings.TrapMouse = this.chkTrapMouse.Checked;
            GlobalSettings.Settings.TrapToggleKeyCode = this.trapToggleKey;

            GlobalSettings.Settings.Capitalization = this.rdbFollowKeystate.Checked
                ? CapitalizationMethod.FollowKeys
                : this.rdbAlwaysLower.Checked
                    ? CapitalizationMethod.Lowercase
                    : CapitalizationMethod.Capitalize;
            GlobalSettings.Settings.FollowShiftForCapsInsensitive = this.chkFollowShiftCapsInsensitive.Checked;
            GlobalSettings.Settings.FollowShiftForCapsSensitive = this.chkFollowShiftCapsSensitive.Checked;

            GlobalSettings.Settings.MouseFromCenter = this.chkMouseFromCenter.Checked;
            MouseState.SetMouseFromCenter(GlobalSettings.Settings.MouseFromCenter);

            GlobalSettings.Settings.WindowTitle = this.txtTitle.Text;

            GlobalSettings.Settings.PressHold = (int)this.udPressHold.Value;

            GlobalSettings.Save();

            this.DialogResult = DialogResult.OK;
        }

        /// <summary>
        /// Handles the setting of a new trap hotkey, if we are capturing, the pressed key is stored and the capturing
        /// state is removed.
        /// </summary>
        private void txtToggleKey_KeyUp(object sender, KeyEventArgs e)
        {
            if (!this.capturingKey) return;

            this.txtToggleKey.Text = e.KeyCode.ToString();
            this.trapToggleKey = (int)e.KeyCode;

            e.SuppressKeyPress = true;
            this.capturingKey = false;
            HookManager.EnableMouseHook();
            HookManager.EnableKeyboardHook();
        }

        /// <summary>
        /// Sets the capturing state for the trap hotkey. Any key pressed will be the hotkey.
        /// </summary>
        private void txtToggleKey_DoubleClick(object sender, System.EventArgs e)
        {
            HookManager.DisableKeyboardHook();
            HookManager.DisableMouseHook();
            this.capturingKey = true;
            this.txtToggleKey.Text = "Press a key...";
        }

        /// <summary>
        /// Updates the enabled state of the follow shift check boxes.
        /// </summary>
        private void rdbFollowKeystate_CheckedChanged(object sender, System.EventArgs e)
        {
            this.chkFollowShiftCapsInsensitive.Enabled = !this.rdbFollowKeystate.Checked;
            this.chkFollowShiftCapsSensitive.Enabled = !this.rdbFollowKeystate.Checked;
        }
    }
}
