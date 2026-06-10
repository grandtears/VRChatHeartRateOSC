using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace VRChatHeartRateOSC
{
    public partial class MainWindow
    {
        private void ChkManualSend_Checked(object sender, RoutedEventArgs e)
        {
            // マニュアル送信を開始すると右側の設定パネルを展開する。
            ManualPanel.Visibility = Visibility.Visible;
            Width = ExpandedWindowWidth;
            ChkManualSend.Content = "MANUAL SEND : ON";

            // 開始時だけ入力値を検証し、以降の送信中は保存済み設定を使う。
            if (!TryReadManualSettings(out ManualHeartRateTemplate settings))
            {
                ChkManualSend.IsChecked = false;
                return;
            }

            _activeManualSettings = settings;
            ChkOsc.IsChecked = true;
            _manualBpm = Math.Clamp(_manualBpm == 0 ? settings.MinBpm : _manualBpm, settings.MinBpm, settings.MaxBpm);
            _manualSendTimer.Interval = TimeSpan.FromMilliseconds(settings.IntervalMs);
            _manualSendTimer.Start();
            TxtManualStatus.Text = "Manual send is running.";
            SetSendSourceState("MANUAL", true, Color.FromRgb(54, 202, 145));
        }

        private void ChkManualSend_Unchecked(object sender, RoutedEventArgs e)
        {
            _manualSendTimer.Stop();
            ManualPanel.Visibility = Visibility.Collapsed;
            Width = CollapsedWindowWidth;
            ChkManualSend.Content = "MANUAL SEND : OFF";
            TxtManualStatus.Text = "Manual send is stopped.";
            _activeManualSettings = null;
            UpdateIdleSendSourceState();
        }

        private void ManualSendTimer_Tick(object? sender, EventArgs e)
        {
            // 入力中の一時的不整合で送信を止めないため、テキストボックスは読まない。
            ManualHeartRateTemplate? settings = _activeManualSettings;
            if (settings == null)
            {
                ChkManualSend.IsChecked = false;
                return;
            }

            _manualSendTimer.Interval = TimeSpan.FromMilliseconds(settings.IntervalMs);

            // 前回値から最大変化量以内でランダムに上下させる。
            int delta = _random.Next(-settings.MaxStep, settings.MaxStep + 1);
            if (delta == 0 && settings.MaxStep > 0)
            {
                delta = _random.Next(0, 2) == 0 ? -1 : 1;
            }

            _manualBpm = Math.Clamp(_manualBpm + delta, settings.MinBpm, settings.MaxBpm);

            TxtBpm.Text = _manualBpm.ToString();
            TxtLastTime.Text = DateTime.Now.ToString("HH:mm:ss");
            SendHeartRateOsc(_manualBpm);
            SetSendSourceState("MANUAL", true, Color.FromRgb(54, 202, 145));
        }

        private void CmbManualTemplates_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbManualTemplates.SelectedItem is not string selectedName)
            {
                return;
            }

            ManualHeartRateTemplate? template =
                _manualTemplates.FirstOrDefault(item => item.Name == selectedName);

            if (template == null)
            {
                return;
            }

            ApplyManualTemplate(template);
        }

        private void BtnSaveTemplate_Click(object sender, RoutedEventArgs e)
        {
            // 入力値の不整合エラーは Save 押下時にだけ表示する。
            if (!TryReadManualSettings(out ManualHeartRateTemplate template))
            {
                return;
            }

            int index = _manualTemplates.FindIndex(item => item.Name == template.Name);
            if (index >= 0)
            {
                _manualTemplates[index] = template;
            }
            else
            {
                _manualTemplates.Add(template);
            }

            SaveManualTemplates();
            RefreshManualTemplateList(template.Name);
            if (ChkManualSend.IsChecked == true)
            {
                // 送信中の場合は、保存された設定を次回 tick から反映する。
                _activeManualSettings = template;
                _manualBpm = Math.Clamp(_manualBpm == 0 ? template.MinBpm : _manualBpm, template.MinBpm, template.MaxBpm);
                _manualSendTimer.Interval = TimeSpan.FromMilliseconds(template.IntervalMs);
            }

            TxtManualStatus.Text = "Template saved.";
        }

        private void BtnDeleteTemplate_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtTemplateName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            _manualTemplates.RemoveAll(item => item.Name == name);
            SaveManualTemplates();
            RefreshManualTemplateList(_manualTemplates.FirstOrDefault()?.Name);
            TxtManualStatus.Text = "Template deleted.";
        }

        private void LoadManualTemplates()
        {
            _manualTemplates = _manualTemplateStore.Load();
            RefreshManualTemplateList(_manualTemplates[0].Name);
        }

        private void SaveManualTemplates()
        {
            _manualTemplateStore.Save(_manualTemplates);
        }

        private void RefreshManualTemplateList(string? selectedName)
        {
            CmbManualTemplates.ItemsSource = _manualTemplates
                .OrderBy(item => item.Name)
                .Select(item => item.Name)
                .ToList();

            if (!string.IsNullOrWhiteSpace(selectedName))
            {
                CmbManualTemplates.SelectedItem = selectedName;
            }
        }

        private void ApplyManualTemplate(ManualHeartRateTemplate template)
        {
            TxtTemplateName.Text = template.Name;
            TxtManualMinBpm.Text = template.MinBpm.ToString();
            TxtManualMaxBpm.Text = template.MaxBpm.ToString();
            TxtManualMaxStep.Text = template.MaxStep.ToString();
            TxtManualIntervalMs.Text = template.IntervalMs.ToString();
        }

        private bool TryReadManualSettings(out ManualHeartRateTemplate settings)
        {
            settings = new ManualHeartRateTemplate
            {
                Name = TxtTemplateName.Text.Trim()
            };

            if (string.IsNullOrWhiteSpace(settings.Name))
            {
                MessageBox.Show("テンプレート名を入力してください。", "マニュアル送信設定エラー");
                return false;
            }

            if (!int.TryParse(TxtManualMinBpm.Text, out int minBpm) ||
                !int.TryParse(TxtManualMaxBpm.Text, out int maxBpm) ||
                !int.TryParse(TxtManualMaxStep.Text, out int maxStep) ||
                !int.TryParse(TxtManualIntervalMs.Text, out int intervalMs))
            {
                MessageBox.Show("マニュアル送信設定は整数で入力してください。", "マニュアル送信設定エラー");
                return false;
            }

            if (minBpm < 1 || maxBpm < minBpm)
            {
                MessageBox.Show("最小心拍と最大心拍の範囲を確認してください。", "マニュアル送信設定エラー");
                return false;
            }

            if (maxStep < 0)
            {
                MessageBox.Show("1回あたりの変化量の最大は0以上にしてください。", "マニュアル送信設定エラー");
                return false;
            }

            if (intervalMs < 100)
            {
                MessageBox.Show("更新間隔は100ms以上にしてください。", "マニュアル送信設定エラー");
                return false;
            }

            settings.MinBpm = minBpm;
            settings.MaxBpm = maxBpm;
            settings.MaxStep = maxStep;
            settings.IntervalMs = intervalMs;
            return true;
        }
    }
}
