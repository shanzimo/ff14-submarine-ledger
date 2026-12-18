using ACT.SubmarineLedger.Models;

namespace ACT.SubmarineLedger.Storage
{
    public sealed class SettingsStore
    {
        private readonly object _syncRoot = new object();
        private readonly string _filePath;
        private PluginSettings _settings;

        public SettingsStore(string filePath)
        {
            _filePath = filePath;
            _settings = JsonFile.Load<PluginSettings>(filePath, new PluginSettings());
        }

        public PluginSettings Get()
        {
            lock (_syncRoot)
            {
                return _settings.Clone();
            }
        }

        public void Save(PluginSettings settings)
        {
            lock (_syncRoot)
            {
                _settings = settings.Clone();
                JsonFile.Save(_filePath, _settings);
            }
        }
    }
}
