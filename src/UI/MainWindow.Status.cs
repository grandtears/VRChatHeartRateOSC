using System;
using System.Windows.Media;

namespace VRChatHeartRateOSC
{
    public partial class MainWindow
    {
        private void VrChatStatusTimer_Tick(object? sender, EventArgs e)
        {
            UpdateVrChatState();
        }

        private void UpdateVrChatState()
        {
            bool isRunning = VrChatProcess.IsRunning();

            TxtVrChat.Text = isRunning ? "RUNNING" : "NOT RUNNING";
            TxtVrChat.Foreground = isRunning
                ? new SolidColorBrush(Color.FromRgb(32, 132, 98))
                : new SolidColorBrush(Color.FromRgb(122, 152, 166));

            VrChatLamp.Fill = isRunning
                ? new SolidColorBrush(Color.FromRgb(54, 202, 145))
                : new SolidColorBrush(Color.FromRgb(184, 213, 224));
        }

        private void SetSendSourceState(string text, bool active, Color activeColor)
        {
            // 同じ状態を再設定しないことで、送信中ランプの不要な点滅を防ぐ。
            if (_currentSendSourceText == text && _currentSendSourceActive == active)
            {
                return;
            }

            _currentSendSourceText = text;
            _currentSendSourceActive = active;

            TxtSendSource.Text = text;
            TxtSendSource.Foreground = active
                ? new SolidColorBrush(activeColor)
                : new SolidColorBrush(Color.FromRgb(122, 152, 166));

            SendSourceLamp.Fill = active
                ? new SolidColorBrush(activeColor)
                : new SolidColorBrush(Color.FromRgb(184, 213, 224));
        }

        private void UpdateIdleSendSourceState()
        {
            if (ChkManualSend.IsChecked == true)
            {
                SetSendSourceState("MANUAL", true, Color.FromRgb(54, 202, 145));
                return;
            }

            SetSendSourceState("IDLE", false, Color.FromRgb(184, 213, 224));
        }
    }
}
