namespace VRChatHeartRateOSC
{
    internal sealed class ManualHeartRateTemplate
    {
        public string Name { get; set; } = string.Empty;
        public int MinBpm { get; set; }
        public int MaxBpm { get; set; }
        public int MaxStep { get; set; }
        public int IntervalMs { get; set; }
    }
}
