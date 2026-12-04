using System;
using System.Drawing;
using System.Windows.Forms;
using ConCon.Platform;

namespace ConCon.UI
{
    internal sealed class TaskbarWatcherForm : Form
    {
        private readonly uint _taskbarCreatedMsg;
        private readonly Action _onEnvironmentChanged;

        public TaskbarWatcherForm(Action onEnvironmentChanged)
        {
            _onEnvironmentChanged = onEnvironmentChanged;
            _taskbarCreatedMsg = NativeMethods.RegisterWindowMessage("TaskbarCreated");

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(-32000, -32000);
            Size = new Size(1, 1);
            Opacity = 0;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (_taskbarCreatedMsg != 0 && (uint)m.Msg == _taskbarCreatedMsg)
            {
                if (_onEnvironmentChanged != null)
                {
                    _onEnvironmentChanged();
                }
            }
            else if (m.Msg == NativeMethods.WM_SETTINGCHANGE ||
                     m.Msg == NativeMethods.WM_DISPLAYCHANGE ||
                     m.Msg == NativeMethods.WM_DPICHANGED)
            {
                if (_onEnvironmentChanged != null)
                {
                    _onEnvironmentChanged();
                }
            }

            base.WndProc(ref m);
        }
    }
}
