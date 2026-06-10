using System;
using System.Windows;

namespace VRChatHeartRateOSC
{
    public partial class MainWindow
    {
        private void ChkOsc_Checked(object sender, RoutedEventArgs e)
        {
            ChkOsc.Content = "OSC SEND : ON";
            UpdateIdleSendSourceState();
        }

        private void ChkOsc_Unchecked(object sender, RoutedEventArgs e)
        {
            ChkOsc.Content = "OSC SEND : OFF";
            if (ChkManualSend.IsChecked == true)
            {
                ChkManualSend.IsChecked = false;
            }

            UpdateIdleSendSourceState();
        }

        private void SendHeartRateOsc(int bpm)
        {
            try
            {
                _oscSender.SendHeartRate(bpm);
            }
            catch (Exception ex)
            {
                ChkOsc.IsChecked = false;
                MessageBox.Show(ex.Message, "OSC送信エラー");
            }
        }
    }
}
