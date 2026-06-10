using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace VRChatHeartRateOSC
{
    internal sealed class ManualTemplateStore
    {
        private const string FileName = "manual-heart-rate-templates.json";

        private readonly string _templatePath;

        public ManualTemplateStore(string baseDirectory)
        {
            // プリセット JSON は exe と同じフォルダへ保存する。
            _templatePath = Path.Combine(baseDirectory, FileName);
        }

        public List<ManualHeartRateTemplate> Load()
        {
            try
            {
                // ファイルがない初回起動では、後続のデフォルトプリセットを使う。
                if (File.Exists(_templatePath))
                {
                    string json = File.ReadAllText(_templatePath);
                    return JsonSerializer.Deserialize<List<ManualHeartRateTemplate>>(json) ?? CreateDefaultTemplates();
                }
            }
            catch
            {
                return CreateDefaultTemplates();
            }

            return CreateDefaultTemplates();
        }

        public void Save(List<ManualHeartRateTemplate> templates)
        {
            // Save/Delete が押されたときだけ JSON を作成または更新する。
            string? directory = Path.GetDirectoryName(_templatePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            string json = JsonSerializer.Serialize(templates, options);
            File.WriteAllText(_templatePath, json);
        }

        private static List<ManualHeartRateTemplate> CreateDefaultTemplates()
        {
            return new List<ManualHeartRateTemplate>
            {
                new()
                {
                    Name = "Default",
                    MinBpm = 60,
                    MaxBpm = 120,
                    MaxStep = 3,
                    IntervalMs = 1000
                }
            };
        }
    }
}
