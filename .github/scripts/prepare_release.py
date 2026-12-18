"""Validate the runtime package referenced by update/latest.json and write release notes."""
import hashlib
import json
import os
import zipfile

tag = os.environ["TAG"]
asset = os.environ["ASSET"]

with open("update/latest.json", encoding="utf-8") as handle:
    manifest = json.load(handle)

expected_version = tag.lstrip("v")
if manifest["version"] != expected_version:
    raise SystemExit(f"tag {tag} does not match manifest version {manifest['version']}")
if manifest["package"] != asset:
    raise SystemExit(f"manifest package {manifest['package']} does not match {asset}")

with open(asset, "rb") as handle:
    digest = hashlib.sha256(handle.read()).hexdigest()
if digest != manifest["sha256"].lower():
    raise SystemExit(f"sha256 mismatch: file {digest}, manifest {manifest['sha256']}")

with zipfile.ZipFile(asset) as archive:
    names = archive.namelist()
    if names != ["ACT.SubmarineLedger.dll", "item-catalog.json"]:
        raise SystemExit(f"unexpected package entries: {names}")

notes = f"""## 山末的潜水艇收益计算器 {tag}

{manifest.get('notes', '')}

### 附件说明
附件 `ACT.SubmarineLedger.Plugin.{tag}.zip` 仅包含运行时所需的两个文件，不含源码、PDB 或用户数据：

- `ACT.SubmarineLedger.dll`（程序集版本 {manifest['version']}.0）
- `item-catalog.json`（物品名称与商店静态价目录）

### 安装
1. 关闭 ACT；
2. 解压附件；
3. 将 `ACT.SubmarineLedger.dll` 与 `item-catalog.json` 放入 ACT 插件目录（覆盖已有文件）；
4. 重新启动 ACT，打开「山末的潜水艇收益计算器」标签页；
5. 旧版本也可直接在插件状态栏点击「检查更新」自动升级到本版本。

### 校验
- 安装包 SHA-256：`{digest}`
- 插件内更新清单：仓库 `update/latest.json`
"""

with open("release-notes.md", "w", encoding="utf-8") as handle:
    handle.write(notes)

print(f"validated {asset} ({digest})")
