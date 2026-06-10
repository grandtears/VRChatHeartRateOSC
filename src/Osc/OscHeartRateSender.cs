using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;

namespace VRChatHeartRateOSC
{
    internal sealed class OscHeartRateSender : IDisposable
    {
        // VRChat OSC はローカル PC の 9000 番ポートへ送る。
        private const string OscHost = "127.0.0.1";
        private const int OscPort = 9000;

        // Beko.BluetoothHeartRateOSC 互換のアバターパラメータ名。
        private const string HeartRateIntOscAddress = "/avatar/parameters/HR";
        private const string HeartRateFloatOscAddress = "/avatar/parameters/HRPercent";

        // HRPercent はこの範囲を 0.0 から 1.0 に正規化して送る。
        private const int HeartRateRangeMin = 80;
        private const int HeartRateRangeMax = 160;

        private UdpClient? _client;

        public void SendHeartRate(int bpm)
        {
            _client ??= new UdpClient();

            // HR は int BPM、HRPercent は正規化した float として同時送信する。
            float heartRateRangeFactor = CalculateHeartRateRangeFactor(bpm);

            byte[] intMessage = BuildOscIntMessage(HeartRateIntOscAddress, bpm);
            byte[] floatMessage = BuildOscFloatMessage(HeartRateFloatOscAddress, heartRateRangeFactor);

            _client.Send(intMessage, intMessage.Length, OscHost, OscPort);
            _client.Send(floatMessage, floatMessage.Length, OscHost, OscPort);
        }

        public void Dispose()
        {
            _client?.Dispose();
        }

        private static byte[] BuildOscIntMessage(string address, int value)
        {
            var bytes = new List<byte>();

            // OSC 文字列は NULL 終端し、4 byte 境界にパディングする必要がある。
            AddOscString(bytes, address);
            AddOscString(bytes, ",i");

            byte[] valueBytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(valueBytes);
            }

            bytes.AddRange(valueBytes);
            return bytes.ToArray();
        }

        private static byte[] BuildOscFloatMessage(string address, float value)
        {
            var bytes = new List<byte>();

            // OSC の float 型タグは ",f"。値はビッグエンディアンで送る。
            AddOscString(bytes, address);
            AddOscString(bytes, ",f");

            byte[] valueBytes = BitConverter.GetBytes(value);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(valueBytes);
            }

            bytes.AddRange(valueBytes);
            return bytes.ToArray();
        }

        private static float CalculateHeartRateRangeFactor(int bpm)
        {
            // Beko.BluetoothHeartRateOSC のデフォルト範囲に合わせて 0.0-1.0 に丸める。
            if (bpm <= HeartRateRangeMin)
            {
                return 0f;
            }

            if (bpm >= HeartRateRangeMax)
            {
                return 1f;
            }

            return (bpm - HeartRateRangeMin) / (float)(HeartRateRangeMax - HeartRateRangeMin);
        }

        private static void AddOscString(List<byte> bytes, string value)
        {
            bytes.AddRange(Encoding.ASCII.GetBytes(value));
            bytes.Add(0);

            while (bytes.Count % 4 != 0)
            {
                bytes.Add(0);
            }
        }
    }
}
