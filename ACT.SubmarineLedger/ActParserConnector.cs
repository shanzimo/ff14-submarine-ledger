using System;
using System.Linq;
using System.Windows.Forms;
using Advanced_Combat_Tracker;
using FFXIVPlugin = FFXIV_ACT_Plugin.FFXIV_ACT_Plugin;

namespace ACT.SubmarineLedger
{
    internal sealed class ActParserConnector
    {
        private readonly Action<byte[]> _received;
        private readonly Action<string> _status;
        private readonly Timer _timer;
        private FFXIVPlugin _attachedPlugin;
        private bool _lastAttachedState;

        public ActParserConnector(Action<byte[]> received, Action<string> status)
        {
            _received = received;
            _status = status;
            _timer = new Timer();
            _timer.Interval = 2000;
            _timer.Tick += delegate { Attach(); };
        }

        public void Start()
        {
            Attach();
            _timer.Start();
        }

        public void Stop()
        {
            _timer.Stop();
            Detach();
        }

        private void Attach()
        {
            try
            {
                if (ActGlobals.oFormActMain == null)
                {
                    ReportState(false, "等待 ACT 主窗口");
                    return;
                }

                var pluginData = ActGlobals.oFormActMain.ActPlugins.FirstOrDefault(delegate(ActPluginData data)
                {
                    return data.pluginObj != null && data.pluginObj.GetType().FullName == "FFXIV_ACT_Plugin.FFXIV_ACT_Plugin";
                });

                FFXIVPlugin candidate = pluginData == null ? null : pluginData.pluginObj as FFXIVPlugin;
                if (candidate == null)
                {
                    Detach();
                    ReportState(false, "未找到 FFXIV 解析插件，请先加载并启动它");
                    return;
                }

                if (ReferenceEquals(_attachedPlugin, candidate))
                    return;

                Detach();
                _attachedPlugin = candidate;
                _attachedPlugin.DataSubscription.NetworkReceived += OnNetworkReceived;
                ReportState(true, "已连接 FFXIV 解析插件，等待收艇");
            }
            catch (Exception exception)
            {
                Detach();
                ReportState(false, "连接 FFXIV 解析插件失败：" + exception.Message);
            }
        }

        private void Detach()
        {
            if (_attachedPlugin != null)
            {
                try
                {
                    _attachedPlugin.DataSubscription.NetworkReceived -= OnNetworkReceived;
                }
                catch
                {
                }
                _attachedPlugin = null;
            }
        }

        private void OnNetworkReceived(string connection, long epoch, byte[] message)
        {
            try
            {
                _received(message);
            }
            catch (Exception exception)
            {
                _status("收艇数据处理失败：" + exception.Message);
            }
        }

        private void ReportState(bool attached, string message)
        {
            if (_lastAttachedState == attached && attached)
                return;

            _lastAttachedState = attached;
            _status(message);
        }
    }
}
