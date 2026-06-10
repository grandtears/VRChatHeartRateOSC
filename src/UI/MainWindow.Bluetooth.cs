using System;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;

namespace VRChatHeartRateOSC
{
    public partial class MainWindow
    {
        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SetConnectionState("SEARCHING", false);
                await ConnectHeartRateDeviceAsync();
            }
            catch (Exception ex)
            {
                SetConnectionState("ERROR", false);
                MessageBox.Show(ex.Message, "エラー");
            }
        }

        private async Task ConnectHeartRateDeviceAsync()
        {
            // Heart Rate Service を公開している Bluetooth LE デバイスを探す。
            string selector = GattDeviceService.GetDeviceSelectorFromUuid(HeartRateServiceUuid);

            DeviceInformationCollection devices =
                await DeviceInformation.FindAllAsync(selector);

            if (devices.Count == 0)
            {
                SetConnectionState("NOT FOUND", false);
                MessageBox.Show("Heart Rate Service対応のBluetooth心拍計が見つかりませんでした。");
                return;
            }

            DeviceInformation deviceInfo = devices.First();

            _device = await BluetoothLEDevice.FromIdAsync(deviceInfo.Id);

            if (_device == null)
            {
                SetConnectionState("FAILED", false);
                return;
            }

            TxtDeviceName.Text = string.IsNullOrWhiteSpace(_device.Name)
                ? "Unknown Device"
                : _device.Name;

            // 心拍サービスと Heart Rate Measurement キャラクタリスティックを取得する。
            var serviceResult =
                await _device.GetGattServicesForUuidAsync(HeartRateServiceUuid);

            if (serviceResult.Status != GattCommunicationStatus.Success ||
                serviceResult.Services.Count == 0)
            {
                SetConnectionState("NO SERVICE", false);
                return;
            }

            var heartRateService = serviceResult.Services[0];

            var characteristicResult =
                await heartRateService.GetCharacteristicsForUuidAsync(HeartRateMeasurementUuid);

            if (characteristicResult.Status != GattCommunicationStatus.Success ||
                characteristicResult.Characteristics.Count == 0)
            {
                SetConnectionState("NO BPM", false);
                return;
            }

            _heartRateCharacteristic = characteristicResult.Characteristics[0];
            _heartRateCharacteristic.ValueChanged += HeartRate_ValueChanged;

            // Notify を有効にすると、心拍計側の更新ごとに ValueChanged が呼ばれる。
            var notifyStatus =
                await _heartRateCharacteristic.WriteClientCharacteristicConfigurationDescriptorAsync(
                    GattClientCharacteristicConfigurationDescriptorValue.Notify);

            if (notifyStatus != GattCommunicationStatus.Success)
            {
                SetConnectionState("NOTIFY NG", false);
                return;
            }

            await ReadBatteryAsync();

            SetConnectionState("ONLINE", true);
        }

        private void HeartRate_ValueChanged(
            GattCharacteristic sender,
            GattValueChangedEventArgs args)
        {
            byte[] data = args.CharacteristicValue.ToArray();
            int bpm = ParseHeartRate(data);

            Dispatcher.Invoke(() =>
            {
                // マニュアル送信中は実測値と二重送信しない。
                if (ChkManualSend.IsChecked == true)
                {
                    return;
                }

                TxtBpm.Text = bpm.ToString();
                TxtLastTime.Text = DateTime.Now.ToString("HH:mm:ss");

                if (ChkOsc.IsChecked == true)
                {
                    SendHeartRateOsc(bpm);
                    SetSendSourceState("ACTUAL HR", true, Color.FromRgb(66, 189, 245));
                }
                else
                {
                    UpdateIdleSendSourceState();
                }
            });
        }

        private int ParseHeartRate(byte[] data)
        {
            if (data.Length < 2)
                return 0;

            // Bluetooth Heart Rate Measurement は flags で BPM のサイズが変わる。
            byte flags = data[0];
            bool isUInt16 = (flags & 0x01) != 0;

            if (isUInt16)
            {
                if (data.Length < 3)
                    return 0;

                return BitConverter.ToUInt16(data, 1);
            }

            return data[1];
        }

        private async Task ReadBatteryAsync()
        {
            if (_device == null)
                return;

            var serviceResult =
                await _device.GetGattServicesForUuidAsync(BatteryServiceUuid);

            if (serviceResult.Status != GattCommunicationStatus.Success ||
                serviceResult.Services.Count == 0)
            {
                TxtBattery.Text = "--%";
                return;
            }

            var batteryService = serviceResult.Services[0];

            var characteristicResult =
                await batteryService.GetCharacteristicsForUuidAsync(BatteryLevelUuid);

            if (characteristicResult.Status != GattCommunicationStatus.Success ||
                characteristicResult.Characteristics.Count == 0)
            {
                TxtBattery.Text = "--%";
                return;
            }

            var batteryCharacteristic = characteristicResult.Characteristics[0];

            var readResult = await batteryCharacteristic.ReadValueAsync();

            if (readResult.Status != GattCommunicationStatus.Success)
            {
                TxtBattery.Text = "--%";
                return;
            }

            byte[] data = readResult.Value.ToArray();

            if (data.Length > 0)
            {
                TxtBattery.Text = $"{data[0]}%";
            }
        }

        private void SetConnectionState(string text, bool connected)
        {
            TxtConnection.Text = text;

            ConnectionLamp.Fill = connected
                ? new SolidColorBrush(Color.FromRgb(54, 202, 145))
                : new SolidColorBrush(Color.FromRgb(184, 213, 224));
        }
    }
}
