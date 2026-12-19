using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ACT.SubmarineLedger.Services
{
    [DataContract]
    public sealed class UpdateManifest
    {
        [DataMember(Name = "version", Order = 1)]
        public string Version { get; set; }

        [DataMember(Name = "package", Order = 2)]
        public string Package { get; set; }

        [DataMember(Name = "sha256", Order = 3)]
        public string Sha256 { get; set; }

        [DataMember(Name = "notes", Order = 4)]
        public string Notes { get; set; }

        [DataMember(Name = "publishedAt", Order = 5)]
        public string PublishedAt { get; set; }
    }

    public sealed class UpdateCheckResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public Version CurrentVersion { get; set; }
        public Version LatestVersion { get; set; }
        public bool IsUpdateAvailable { get; set; }
        public UpdateManifest Manifest { get; set; }
        public string DownloadUrl { get; set; }
    }

    public sealed class UpdateDownloadResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public string StagingDirectory { get; set; }
        public string DllPath { get; set; }
        public string CatalogPath { get; set; }
        public long PackageBytes { get; set; }
    }

    public sealed class UpdateApplyResult
    {
        public bool Success { get; set; }
        public bool NeedsProcessExit { get; set; }
        public string Error { get; set; }
        public string Message { get; set; }
    }

    public sealed class PluginUpdateService
    {
        public const string DefaultOwner = "shanzimo";
        public const string DefaultRepo = "ff14-submarine-ledger";
        public const string ManifestPath = "update/latest.json";
        public const string DllFileName = "ACT.SubmarineLedger.dll";
        public const string CatalogFileName = "item-catalog.json";
        public const string BackupSuffix = ".bak";

        private const long MaxDllBytes = 8L * 1024 * 1024;
        private const long MaxCatalogBytes = 40L * 1024 * 1024;
        private const long MaxPackageBytes = 60L * 1024 * 1024;

        private static readonly string[] MirrorTemplates = new string[]
        {
            "https://raw.githubusercontent.com/{0}/{1}/main/",
            "https://gcore.jsdelivr.net/gh/{0}/{1}@main/",
            "https://testingcf.jsdelivr.net/gh/{0}/{1}@main/",
            "https://cdn.jsdelivr.net/gh/{0}/{1}@main/",
            "https://fastly.jsdelivr.net/gh/{0}/{1}@main/",
            "https://gh-proxy.com/https://raw.githubusercontent.com/{0}/{1}/main/",
            "https://ghproxy.net/https://raw.githubusercontent.com/{0}/{1}/main/"
        };

        private readonly string _owner;
        private readonly string _repo;

        public PluginUpdateService()
            : this(DefaultOwner, DefaultRepo)
        {
        }

        public PluginUpdateService(string owner, string repo)
        {
            if (string.IsNullOrWhiteSpace(owner))
                throw new ArgumentException("owner");
            if (string.IsNullOrWhiteSpace(repo))
                throw new ArgumentException("repo");
            _owner = owner.Trim();
            _repo = repo.Trim();
        }

        public string Owner
        {
            get { return _owner; }
        }

        public string Repo
        {
            get { return _repo; }
        }

        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return null;

            string trimmed = text.Trim();
            if (trimmed.Length > 0 && (trimmed[0] == 'v' || trimmed[0] == 'V'))
                trimmed = trimmed.Substring(1);

            int cut = trimmed.IndexOfAny(new char[] { '-', '+', ' ' });
            if (cut >= 0)
                trimmed = trimmed.Substring(0, cut);

            Version parsed;
            if (!Version.TryParse(trimmed, out parsed))
                return null;

            return NormalizeVersion(parsed);
        }

        public static bool IsNewerVersion(Version candidate, Version current)
        {
            if (candidate == null)
                return false;
            if (current == null)
                return true;
            return CompareVersions(candidate, current) > 0;
        }

        private static int CompareVersions(Version left, Version right)
        {
            Version normalizedLeft = NormalizeVersion(left);
            Version normalizedRight = NormalizeVersion(right);
            return normalizedLeft.CompareTo(normalizedRight);
        }

        private static Version NormalizeVersion(Version version)
        {
            if (version == null)
                return null;
            return new Version(version.Major, version.Minor,
                version.Build < 0 ? 0 : version.Build,
                version.Revision < 0 ? 0 : version.Revision);
        }

        private static bool VersionsEqual(Version left, Version right)
        {
            return CompareVersions(left, right) == 0;
        }

        public string[] BuildResourceUrls(string relativePath)
        {
            string clean = (relativePath ?? string.Empty).Trim().TrimStart('/').Replace('\\', '/');
            string[] segments = clean.Split('/');
            StringBuilder encoded = new StringBuilder();
            for (int index = 0; index < segments.Length; index++)
            {
                if (index > 0)
                    encoded.Append('/');
                encoded.Append(Uri.EscapeDataString(segments[index]));
            }

            List<string> urls = new List<string>();
            for (int index = 0; index < MirrorTemplates.Length; index++)
            {
                string prefix = string.Format(CultureInfo.InvariantCulture, MirrorTemplates[index], _owner, _repo);
                urls.Add(prefix + encoded.ToString());
            }
            return urls.ToArray();
        }

        public UpdateCheckResult EvaluateManifest(string json, Version currentVersion)
        {
            if (string.IsNullOrWhiteSpace(json))
                return CheckFailure("更新清单为空");

            UpdateManifest manifest;
            try
            {
                using (MemoryStream stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(UpdateManifest));
                    manifest = serializer.ReadObject(stream) as UpdateManifest;
                }
            }
            catch (Exception exception)
            {
                return CheckFailure("更新清单解析失败：" + exception.Message);
            }

            if (manifest == null)
                return CheckFailure("更新清单解析失败");

            Version latest = ParseVersion(manifest.Version);
            if (latest == null)
                return CheckFailure("更新清单版本号无效");

            string pathError;
            if (!ValidatePackagePath(manifest.Package, out pathError))
                return CheckFailure(pathError);

            if (!string.IsNullOrWhiteSpace(manifest.Sha256) && !IsValidSha256(manifest.Sha256.Trim()))
                return CheckFailure("更新清单中的 SHA-256 格式无效");

            Version baseline = currentVersion ?? new Version(0, 0, 0, 0);
            UpdateCheckResult result = new UpdateCheckResult();
            result.Success = true;
            result.CurrentVersion = baseline;
            result.LatestVersion = latest;
            result.Manifest = manifest;
            result.IsUpdateAvailable = IsNewerVersion(latest, baseline);
            result.DownloadUrl = BuildResourceUrls(manifest.Package)[0];
            return result;
        }

        public async Task<UpdateCheckResult> CheckForUpdateAsync(Version currentVersion)
        {
            EnsureTls();
            UpdateCheckResult lastFailure = null;
            string[] urls = BuildResourceUrls(ManifestPath);
            List<string> errors = new List<string>();
            for (int index = 0; index < urls.Length; index++)
            {
                FetchResult response = await TryFetchStringAsync(urls[index]).ConfigureAwait(false);
                if (!response.Success)
                {
                    lastFailure = CheckFailure("无法连接更新源获取更新清单：" + response.Error);
                    errors.Add(SourceName(urls[index]) + "：" + response.Error);
                    continue;
                }

                UpdateCheckResult evaluated = EvaluateManifest(response.Text, currentVersion);
                if (evaluated.Success)
                    return evaluated;
                lastFailure = evaluated;
                errors.Add(SourceName(urls[index]) + "：" + evaluated.Error);
            }

            if (errors.Count > 0)
                return CheckFailure("无法从更新源获取有效更新清单：\r\n" + string.Join("\r\n", errors.ToArray()));
            return lastFailure ?? CheckFailure("没有可用的更新源");
        }

        public async Task<UpdateDownloadResult> DownloadPackageAsync(UpdateManifest manifest, string stagingRoot = null)
        {
            if (manifest == null)
                return DownloadFailure("更新清单为空");

            string pathError;
            if (!ValidatePackagePath(manifest.Package, out pathError))
                return DownloadFailure(pathError);

            EnsureTls();
            string tempDirectory = DefaultStagingRoot();
            Directory.CreateDirectory(tempDirectory);
            string zipPath = Path.Combine(tempDirectory, "package-" + Guid.NewGuid().ToString("N") + ".zip");
            string lastError = null;
            List<string> errors = new List<string>();
            string[] urls = BuildResourceUrls(manifest.Package);
            string expectedSha256 = string.IsNullOrWhiteSpace(manifest.Sha256) ? null : manifest.Sha256.Trim();
            bool downloaded = false;
            for (int index = 0; index < urls.Length; index++)
            {
                string url = urls[index];
                try
                {
                    await DownloadToFileAsync(url, zipPath).ConfigureAwait(false);
                    // 部分镜像可能返回被拦截页面或旧缓存，必须在本轮就核对哈希，失败则换下一个源
                    if (expectedSha256 != null)
                    {
                        string actualSha256 = ComputeSha256(zipPath);
                        if (!string.Equals(actualSha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("更新包校验失败（SHA-256 不一致）");
                    }
                    downloaded = true;
                    lastError = null;
                    break;
                }
                catch (Exception exception)
                {
                    lastError = DescribeError(exception);
                    errors.Add(SourceName(url) + "：" + lastError);
                    try
                    {
                        if (File.Exists(zipPath))
                            File.Delete(zipPath);
                    }
                    catch
                    {
                    }
                }
            }

            if (!downloaded || !File.Exists(zipPath))
            {
                if (errors.Count == 0)
                    return DownloadFailure("下载更新包失败：" + (lastError ?? "未知错误"));
                return DownloadFailure("下载更新包失败，已尝试 " + errors.Count + " 个更新源：\r\n" +
                    string.Join("\r\n", errors.ToArray()));
            }

            try
            {
                return PreparePackage(zipPath, manifest, stagingRoot);
            }
            finally
            {
                try
                {
                    if (File.Exists(zipPath))
                        File.Delete(zipPath);
                }
                catch
                {
                }
            }
        }

        public UpdateDownloadResult PreparePackage(string zipPath, UpdateManifest manifest, string stagingRoot = null)
        {
            if (manifest == null)
                return DownloadFailure("更新清单为空");

            Version expectedVersion = ParseVersion(manifest.Version);
            if (expectedVersion == null)
                return DownloadFailure("更新清单版本号无效");

            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
                return DownloadFailure("更新包不存在");

            if (!string.IsNullOrWhiteSpace(manifest.Sha256))
            {
                string actualHash = ComputeSha256(zipPath);
                if (!string.Equals(actualHash, manifest.Sha256.Trim(), StringComparison.OrdinalIgnoreCase))
                    return DownloadFailure("更新包校验失败（SHA-256 不一致）");
            }

            string root = string.IsNullOrWhiteSpace(stagingRoot) ? DefaultStagingRoot() : stagingRoot;
            string targetDirectory = Path.Combine(root,
                "v" + SafeFileToken(manifest.Version) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));

            try
            {
                Directory.CreateDirectory(targetDirectory);
                string dllPath = Path.Combine(targetDirectory, DllFileName);
                string catalogPath = Path.Combine(targetDirectory, CatalogFileName);

                using (ZipArchive archive = ZipFile.OpenRead(zipPath))
                {
                    ZipArchiveEntry dllEntry = null;
                    ZipArchiveEntry catalogEntry = null;
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string name = (entry.FullName ?? string.Empty).Replace('\\', '/');
                        if (string.Equals(name, DllFileName, StringComparison.OrdinalIgnoreCase))
                        {
                            if (dllEntry != null)
                                throw new InvalidDataException("更新包包含重复条目：" + name);
                            dllEntry = entry;
                        }
                        else if (string.Equals(name, CatalogFileName, StringComparison.OrdinalIgnoreCase))
                        {
                            if (catalogEntry != null)
                                throw new InvalidDataException("更新包包含重复条目：" + name);
                            catalogEntry = entry;
                        }
                        else
                        {
                            throw new InvalidDataException("更新包包含未允许的条目：" + name);
                        }
                    }

                    if (dllEntry == null || catalogEntry == null)
                        throw new InvalidDataException("更新包缺少必需文件（需要 " + DllFileName + " 与 " + CatalogFileName + "）");
                    if (dllEntry.Length > MaxDllBytes || catalogEntry.Length > MaxCatalogBytes)
                        throw new InvalidDataException("更新包文件大小超出限制");

                    dllEntry.ExtractToFile(dllPath, true);
                    catalogEntry.ExtractToFile(catalogPath, true);
                }

                Version packageVersion = AssemblyName.GetAssemblyName(dllPath).Version;
                if (!VersionsEqual(packageVersion, expectedVersion))
                {
                    throw new InvalidDataException("更新包内的程序集版本 v" + FormatVersion(packageVersion) +
                        " 与清单版本 v" + FormatVersion(expectedVersion) + " 不一致");
                }

                UpdateDownloadResult result = new UpdateDownloadResult();
                result.Success = true;
                result.StagingDirectory = targetDirectory;
                result.DllPath = dllPath;
                result.CatalogPath = catalogPath;
                result.PackageBytes = new FileInfo(zipPath).Length;
                return result;
            }
            catch (Exception exception)
            {
                TryDeleteDirectory(targetDirectory);
                if (exception is InvalidDataException)
                    return DownloadFailure(exception.Message);
                return DownloadFailure("更新包解析失败：" + exception.Message);
            }
        }

        public UpdateApplyResult ApplyStagedUpdate(UpdateDownloadResult staged, string pluginDirectory)
        {
            if (staged == null || !staged.Success)
                return ApplyFailure("没有可安装的更新包", false);

            if (string.IsNullOrWhiteSpace(pluginDirectory) || !Directory.Exists(pluginDirectory))
                return ApplyFailure("未找到插件目录，请确认插件位于可写的插件文件夹中", false);

            if (string.IsNullOrWhiteSpace(staged.DllPath) || !File.Exists(staged.DllPath) ||
                string.IsNullOrWhiteSpace(staged.CatalogPath) || !File.Exists(staged.CatalogPath))
                return ApplyFailure("更新暂存文件缺失，请重新检查更新", false);

            string targetDll = Path.Combine(pluginDirectory, DllFileName);
            string targetCatalog = Path.Combine(pluginDirectory, CatalogFileName);
            string backupPath = targetDll + BackupSuffix;

            try
            {
                CopyCatalogAtomically(staged.CatalogPath, targetCatalog);

                if (!File.Exists(targetDll))
                {
                    File.Copy(staged.DllPath, targetDll, false);
                }
                else
                {
                    try
                    {
                        if (File.Exists(backupPath))
                            File.Delete(backupPath);
                    }
                    catch
                    {
                    }

                    File.Move(targetDll, backupPath);
                    try
                    {
                        File.Copy(staged.DllPath, targetDll, false);
                    }
                    catch
                    {
                        try
                        {
                            if (File.Exists(targetDll))
                                File.Delete(targetDll);
                        }
                        catch
                        {
                        }
                        try
                        {
                            if (File.Exists(backupPath))
                                File.Move(backupPath, targetDll);
                        }
                        catch
                        {
                        }
                        throw;
                    }
                    try
                    {
                        File.Delete(backupPath);
                    }
                    catch
                    {
                    }
                }

                TryDeleteDirectory(staged.StagingDirectory);
                return new UpdateApplyResult
                {
                    Success = true,
                    Message = "更新已安装，重启 ACT 后生效"
                };
            }
            catch (IOException exception)
            {
                return new UpdateApplyResult
                {
                    Success = false,
                    NeedsProcessExit = true,
                    Error = exception.Message
                };
            }
            catch (UnauthorizedAccessException exception)
            {
                return ApplyFailure("没有写入插件目录的权限：" + exception.Message, false);
            }
        }

        public static string ComputeSha256(string filePath)
        {
            using (SHA256 sha256 = SHA256.Create())
            using (FileStream stream = File.OpenRead(filePath))
            {
                byte[] hash = sha256.ComputeHash(stream);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int index = 0; index < hash.Length; index++)
                    builder.Append(hash[index].ToString("x2", CultureInfo.InvariantCulture));
                return builder.ToString();
            }
        }

        public static string BuildDeferredApplyScript(UpdateDownloadResult staged, string pluginDirectory,
            int processId, string actExecutablePath)
        {
            if (staged == null)
                throw new ArgumentNullException("staged");
            if (string.IsNullOrWhiteSpace(pluginDirectory))
                throw new ArgumentException("pluginDirectory");

            string targetDll = Path.Combine(pluginDirectory, DllFileName);
            string targetCatalog = Path.Combine(pluginDirectory, CatalogFileName);
            string backupPath = targetDll + BackupSuffix;
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("$ErrorActionPreference = 'Stop'");
            builder.AppendLine("$deadline = (Get-Date).AddMinutes(30)");
            builder.AppendLine("while ((Get-Process -Id " + processId.ToString(CultureInfo.InvariantCulture) +
                               " -ErrorAction SilentlyContinue) -ne $null) {");
            builder.AppendLine("  if ((Get-Date) -gt $deadline) { exit 2 }");
            builder.AppendLine("  Start-Sleep -Seconds 2");
            builder.AppendLine("}");
            builder.AppendLine("Copy-Item -LiteralPath " + QuotePowerShell(staged.DllPath) +
                               " -Destination " + QuotePowerShell(targetDll) + " -Force");
            builder.AppendLine("Copy-Item -LiteralPath " + QuotePowerShell(staged.CatalogPath) +
                               " -Destination " + QuotePowerShell(targetCatalog) + " -Force");
            builder.AppendLine("Remove-Item -LiteralPath " + QuotePowerShell(backupPath) +
                               " -Force -ErrorAction SilentlyContinue");
            if (!string.IsNullOrWhiteSpace(actExecutablePath))
                builder.AppendLine("Start-Process -FilePath " + QuotePowerShell(actExecutablePath));
            return builder.ToString();
        }

        public static string EncodePowerShellCommand(string script)
        {
            return Convert.ToBase64String(Encoding.Unicode.GetBytes(script ?? string.Empty));
        }

        public static bool TryStartDeferredApply(string script, out string error)
        {
            error = null;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "powershell.exe";
                info.Arguments = "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -EncodedCommand " +
                                 EncodePowerShellCommand(script);
                info.UseShellExecute = false;
                info.CreateNoWindow = true;
                info.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(info);
                return true;
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        private static async Task<FetchResult> TryFetchStringAsync(string url)
        {
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Method = "GET";
                request.Accept = "application/json";
                request.UserAgent = "ACT.SubmarineLedger/1.0";
                request.Timeout = 15000;
                request.ReadWriteTimeout = 15000;
                // 某些 jsDelivr 节点会把 ZIP 301 到不可达的 raw 域名，直接当作当前源失败并切换下一个源
                request.AllowAutoRedirect = false;

                using (WebResponse response = await request.GetResponseAsync().ConfigureAwait(false))
                using (Stream stream = response.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string text = await reader.ReadToEndAsync().ConfigureAwait(false);
                    return new FetchResult { Success = true, Text = text };
                }
            }
            catch (Exception exception)
            {
                return new FetchResult { Success = false, Error = DescribeError(exception) };
            }
        }

        private static async Task DownloadToFileAsync(string url, string filePath)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.Accept = "*/*";
            request.UserAgent = "ACT.SubmarineLedger/1.0";
            request.Timeout = 25000;
            request.ReadWriteTimeout = 25000;
            request.AllowAutoRedirect = false;

            using (WebResponse response = await request.GetResponseAsync().ConfigureAwait(false))
            {
                HttpWebResponse httpResponse = response as HttpWebResponse;
                if (httpResponse != null && httpResponse.ContentLength > MaxPackageBytes)
                    throw new InvalidDataException("更新包大小异常");
                using (Stream input = response.GetResponseStream())
                using (FileStream output = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    await input.CopyToAsync(output).ConfigureAwait(false);
                    output.Flush();
                }
            }

            FileInfo info = new FileInfo(filePath);
            if (info.Length <= 0 || info.Length > MaxPackageBytes)
            {
                try
                {
                    info.Delete();
                }
                catch
                {
                }
                throw new InvalidDataException("更新包大小异常");
            }
        }

        private static string SourceName(string url)
        {
            Uri uri;
            if (Uri.TryCreate(url, UriKind.Absolute, out uri) && !string.IsNullOrEmpty(uri.Host))
                return uri.Host;
            return "更新源";
        }

        private static string DescribeError(Exception exception)
        {
            WebException web = exception as WebException;
            if (web != null)
            {
                HttpWebResponse response = web.Response as HttpWebResponse;
                if (response != null)
                {
                    try
                    {
                        string detail = "HTTP " + ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);
                        string location = response.Headers["Location"];
                        Uri target;
                        if (!string.IsNullOrWhiteSpace(location) &&
                            Uri.TryCreate(location, UriKind.Absolute, out target))
                            detail += "（跳转至 " + target.Host + "）";
                        return detail;
                    }
                    finally
                    {
                        try
                        {
                            response.Close();
                        }
                        catch
                        {
                        }
                    }
                }
                if (web.Status == WebExceptionStatus.NameResolutionFailure)
                    return "域名解析失败";
                if (web.Status == WebExceptionStatus.Timeout)
                    return "连接超时";
                if (web.Status == WebExceptionStatus.ConnectFailure)
                    return "无法建立连接";
            }
            string message = exception.Message ?? string.Empty;
            return string.IsNullOrWhiteSpace(message) ? exception.GetType().Name : message;
        }

        private static bool ValidatePackagePath(string package, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(package))
            {
                error = "更新清单缺少更新包路径";
                return false;
            }

            string normalized = package.Trim().Replace('\\', '/');
            if (normalized.StartsWith("/", StringComparison.Ordinal) ||
                normalized.IndexOf("://", StringComparison.Ordinal) >= 0)
            {
                error = "更新包路径必须是仓库内的相对路径";
                return false;
            }

            string[] segments = normalized.Split('/');
            for (int index = 0; index < segments.Length; index++)
            {
                string segment = segments[index];
                if (segment.Length == 0 || segment == "." || segment == ".." || segment.IndexOf(':') >= 0)
                {
                    error = "更新包路径包含非法片段";
                    return false;
                }
            }
            return true;
        }

        private static bool IsValidSha256(string value)
        {
            if (value == null || value.Length != 64)
                return false;
            for (int index = 0; index < value.Length; index++)
            {
                if (!Uri.IsHexDigit(value[index]))
                    return false;
            }
            return true;
        }

        private static string SafeFileToken(string value)
        {
            StringBuilder builder = new StringBuilder();
            string source = value ?? string.Empty;
            for (int index = 0; index < source.Length; index++)
            {
                char current = source[index];
                builder.Append(char.IsLetterOrDigit(current) || current == '.' || current == '-' || current == '_'
                    ? current
                    : '_');
            }
            return builder.Length == 0 ? "unknown" : builder.ToString();
        }

        private static string FormatVersion(Version version)
        {
            if (version == null)
                return "未知";
            int build = version.Build < 0 ? 0 : version.Build;
            if (version.Revision > 0)
                return version.Major + "." + version.Minor + "." + build + "." + version.Revision;
            return version.Major + "." + version.Minor + "." + build;
        }

        private static string QuotePowerShell(string value)
        {
            return "'" + (value ?? string.Empty).Replace("'", "''") + "'";
        }

        private static string DefaultStagingRoot()
        {
            return Path.Combine(Path.GetTempPath(), "ACT.SubmarineLedger-update");
        }

        private static void CopyCatalogAtomically(string sourcePath, string targetPath)
        {
            string temporaryPath = targetPath + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Copy(sourcePath, temporaryPath, true);
                if (File.Exists(targetPath))
                    File.Replace(temporaryPath, targetPath, null);
                else
                    File.Move(temporaryPath, targetPath);
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath))
                        File.Delete(temporaryPath);
                }
                catch
                {
                }
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return;
            try
            {
                Directory.Delete(path, true);
            }
            catch
            {
            }
        }

        private static void EnsureTls()
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    ServicePointManager.SecurityProtocol | SecurityProtocolType.Tls12;
            }
            catch
            {
            }
        }

        private static UpdateCheckResult CheckFailure(string error)
        {
            UpdateCheckResult result = new UpdateCheckResult();
            result.Success = false;
            result.Error = error;
            return result;
        }

        private static UpdateDownloadResult DownloadFailure(string error)
        {
            UpdateDownloadResult result = new UpdateDownloadResult();
            result.Success = false;
            result.Error = error;
            return result;
        }

        private static UpdateApplyResult ApplyFailure(string error, bool needsProcessExit)
        {
            UpdateApplyResult result = new UpdateApplyResult();
            result.Success = false;
            result.NeedsProcessExit = needsProcessExit;
            result.Error = error;
            return result;
        }

        private sealed class FetchResult
        {
            public bool Success { get; set; }
            public string Text { get; set; }
            public string Error { get; set; }
        }
    }
}
