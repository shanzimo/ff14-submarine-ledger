using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Advanced_Combat_Tracker;
using ACT.SubmarineLedger.UI;

namespace ACT.SubmarineLedger
{
    public static class PluginPathResolver
    {
        public static string ResolvePluginDirectory(string assemblyLocation, string hostPluginFile, string fallbackDirectory)
        {
            string directory = GetDirectorySafe(assemblyLocation);
            if (!string.IsNullOrEmpty(directory))
                return directory;

            directory = GetDirectorySafe(hostPluginFile);
            if (!string.IsNullOrEmpty(directory))
                return directory;

            return string.IsNullOrWhiteSpace(fallbackDirectory)
                ? AppDomain.CurrentDomain.BaseDirectory
                : fallbackDirectory;
        }

        private static string GetDirectorySafe(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return string.Empty;

            try
            {
                return Path.GetDirectoryName(path) ?? string.Empty;
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
            catch (PathTooLongException)
            {
                return string.Empty;
            }
            catch (NotSupportedException)
            {
                return string.Empty;
            }
        }
    }

    public sealed class PluginMain : IActPluginV1
    {
        private Label _statusLabel;
        private LedgerPage _page;
        private ActParserConnector _connector;
        private LedgerController _controller;

        public void InitPlugin(TabPage pluginScreenSpace, Label pluginStatusText)
        {
            _statusLabel = pluginStatusText;
            pluginScreenSpace.Text = "山末的潜水艇收益计算器";
            string dataDirectory = null;

            try
            {
                dataDirectory = GetDataDirectory();
                string pluginDirectory = GetPluginDirectory(pluginScreenSpace);
                string catalogPath = Path.Combine(pluginDirectory, "item-catalog.json");

                _controller = new LedgerController(dataDirectory, catalogPath);
                _page = new LedgerPage(_controller, LedgerPage.ResolveHostDpi(pluginScreenSpace));
                _page.Dock = DockStyle.Fill;
                pluginScreenSpace.Controls.Add(_page);

                _connector = new ActParserConnector(_controller.ProcessNetworkMessage, _page.SetExternalStatus);
                _connector.Start();
                _statusLabel.Text = File.Exists(catalogPath)
                    ? "山末的潜水艇收益计算器已启动"
                    : "山末的潜水艇收益计算器已启动；未找到物品目录，暂以物品 ID 显示";
            }
            catch (Exception exception)
            {
                string errorLogPath;
                bool logSaved = TryWriteInitializationError(dataDirectory, exception, out errorLogPath);
                Label errorLabel = new Label();
                errorLabel.Dock = DockStyle.Fill;
                errorLabel.Padding = new Padding(12);
                errorLabel.Text = "插件初始化失败：\r\n" + exception.GetType().FullName + "：" + exception.Message +
                    (logSaved
                        ? "\r\n\r\n详细异常已保存到：\r\n" + errorLogPath
                        : "\r\n\r\n请检查数据目录权限以及配置文件是否损坏。");
                pluginScreenSpace.Controls.Add(errorLabel);
                if (_statusLabel != null)
                    _statusLabel.Text = "初始化失败";
            }
        }

        private static string GetDataDirectory()
        {
            string localDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localDirectory))
                localDirectory = AppDomain.CurrentDomain.BaseDirectory;
            return Path.Combine(localDirectory, "ACT.SubmarineLedger");
        }

        private string GetPluginDirectory(TabPage pluginScreenSpace)
        {
            string assemblyLocation = string.Empty;
            try
            {
                assemblyLocation = Assembly.GetExecutingAssembly().Location;
            }
            catch (NotSupportedException)
            {
            }

            string hostPluginFile = string.Empty;
            try
            {
                if (ActGlobals.oFormActMain != null)
                {
                    foreach (ActPluginData data in ActGlobals.oFormActMain.ActPlugins)
                    {
                        if (data == null || data.pluginFile == null)
                            continue;
                        if (ReferenceEquals(data.pluginObj, this) || ReferenceEquals(data.tpPluginSpace, pluginScreenSpace))
                        {
                            hostPluginFile = data.pluginFile.FullName;
                            break;
                        }
                    }
                }
            }
            catch
            {
            }

            return PluginPathResolver.ResolvePluginDirectory(
                assemblyLocation, hostPluginFile, AppDomain.CurrentDomain.BaseDirectory);
        }

        private static bool TryWriteInitializationError(string dataDirectory, Exception exception, out string errorLogPath)
        {
            errorLogPath = string.Empty;
            try
            {
                if (string.IsNullOrWhiteSpace(dataDirectory))
                    dataDirectory = GetDataDirectory();
                Directory.CreateDirectory(dataDirectory);
                errorLogPath = Path.Combine(dataDirectory, "initialization-error.log");
                File.WriteAllText(errorLogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + Environment.NewLine + exception,
                    System.Text.Encoding.UTF8);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public void DeInitPlugin()
        {
            if (_connector != null)
            {
                _connector.Stop();
                _connector = null;
            }

            if (_statusLabel != null)
                _statusLabel.Text = "山末的潜水艇收益计算器已卸载";
        }
    }
}
