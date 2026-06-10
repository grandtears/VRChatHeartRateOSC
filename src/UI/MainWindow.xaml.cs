using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;

namespace VRChatHeartRateOSC
{
    public partial class MainWindow : Window
    {
        private static readonly Guid HeartRateServiceUuid =
            Guid.Parse("0000180d-0000-1000-8000-00805f9b34fb");

        private static readonly Guid HeartRateMeasurementUuid =
            Guid.Parse("00002a37-0000-1000-8000-00805f9b34fb");

        private static readonly Guid BatteryServiceUuid =
            Guid.Parse("0000180f-0000-1000-8000-00805f9b34fb");

        private static readonly Guid BatteryLevelUuid =
            Guid.Parse("00002a19-0000-1000-8000-00805f9b34fb");

        // マニュアル送信パネルを開閉するときのウィンドウ幅。
        private const double CollapsedWindowWidth = 470;
        private const double ExpandedWindowWidth = 792;

        private BluetoothLEDevice? _device;
        private GattCharacteristic? _heartRateCharacteristic;
        private readonly OscHeartRateSender _oscSender = new();
        private readonly DispatcherTimer _vrChatStatusTimer;
        private readonly DispatcherTimer _manualSendTimer;
        private readonly ManualTemplateStore _manualTemplateStore;
        private readonly Random _random = new();
        private List<ManualHeartRateTemplate> _manualTemplates = new();
        private int _manualBpm;
        private ManualHeartRateTemplate? _activeManualSettings;
        private string _currentSendSourceText = "IDLE";
        private bool _currentSendSourceActive;

        public MainWindow()
        {
            InitializeComponent();

            _vrChatStatusTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            _vrChatStatusTimer.Tick += VrChatStatusTimer_Tick;
            _vrChatStatusTimer.Start();

            _manualSendTimer = new DispatcherTimer();
            _manualSendTimer.Tick += ManualSendTimer_Tick;

            _manualTemplateStore = new ManualTemplateStore(AppContext.BaseDirectory);

            LoadManualTemplates();
            UpdateVrChatState();
        }

        protected override async void OnClosed(EventArgs e)
        {
            // 終了時はタイマー、Bluetooth Notify、UDP を順に片付ける。
            _vrChatStatusTimer.Stop();
            _vrChatStatusTimer.Tick -= VrChatStatusTimer_Tick;
            _manualSendTimer.Stop();
            _manualSendTimer.Tick -= ManualSendTimer_Tick;

            if (_heartRateCharacteristic != null)
            {
                _heartRateCharacteristic.ValueChanged -= HeartRate_ValueChanged;

                await _heartRateCharacteristic
                    .WriteClientCharacteristicConfigurationDescriptorAsync(
                        GattClientCharacteristicConfigurationDescriptorValue.None);
            }

            _oscSender.Dispose();
            _device?.Dispose();

            base.OnClosed(e);
        }
    }
}
