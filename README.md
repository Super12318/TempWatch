# 温巡 · TempWatch

> **一个用来查看电脑各处温度的 Windows 桌面小工具**：把 CPU、显卡、主板、硬盘、内存、电池的温度集中到一屏，并提供实时曲线、最低/平均/最高统计和 CSV 记录。

[![Platform](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-2563eb)](https://github.com/Super12318/TempWatch/releases/latest)
[![Release](https://img.shields.io/github/v/release/Super12318/TempWatch?label=release)](https://github.com/Super12318/TempWatch/releases/latest)
[![License](https://img.shields.io/badge/license-MIT-green)](LICENSE)

[下载最新版（便携 ZIP）](https://github.com/Super12318/TempWatch/releases/latest) · [直接运行](#直接运行) · [构建源码](#从源码构建)

![温度总览](assets/screenshot-overview.png)

## 这是什么

- 一个 **Windows 电脑温度统计/监测应用**，不是驱动，不做烤机测试，也不修改风扇、电压或功耗设置。
- 采用深色界面，启动后自动读取温度；即使不安装驱动，通常也能看到显卡等传感器。
- 所有温度数据只保存在本机，**不上传网络、不要求登录、不包含广告**。

## 能做什么

| 功能 | 说明 |
|---|---|
| 温度总览 | CPU、显卡、主板、硬盘、内存、电池 6 类卡片 |
| 全部传感器 | 按硬件分组列出每一路温度、当前值、温度条和状态 |
| 趋势统计 | 1 / 5 / 15 / 30 分钟曲线，以及本次运行最低 / 平均 / 最高 |
| CSV 记录 | 自动按日保存到 `%LOCALAPPDATA%\TempWatch\logs\`，目录不可写时回退到程序目录 `data\logs\` |
| 快照导出 | 一键导出当前快照 CSV |
| 采样间隔 | 1 / 2 / 5 / 10 秒可调，支持暂停与 F5 立即刷新 |
| 便携使用 | 解压即用，关闭时释放传感器资源，默认单实例运行 |

## 直接运行

1. 从 [Releases](https://github.com/Super12318/TempWatch/releases/latest) 下载 `TempWatch-v1.0.0-win64.zip`，解压整个文件夹。
   - **不要只复制 `TempWatch.exe`**：同目录 DLL 和 `deps` 文件夹是传感器组件。
2. 双击 `TempWatch.exe`。
3. 首次想看 CPU / 主板温度时，点右上角或侧栏底部的「启用完整监测」：
   - 在 UAC 弹窗中允许管理员权限；
   - 按提示安装 PawnIO 传感器驱动（安装包已放在 `deps\PawnIO_setup.exe`）；
   - 安装完成后程序自动重启。
4. 不安装驱动也能查看显卡等不需要底层驱动的传感器。

> 程序未做商业代码签名，Windows SmartScreen 首次运行可能提示；确认文件来自本仓库后，选择「更多信息 → 仍要运行」。不要从第三方转载链接下载。

## 传感器说明：为什么有些卡片显示「未就绪」

「未就绪」表示程序没有拿到有效温度值，**不是 0°C，也不是崩溃**。

| 部件 | 数据来源 | 是否需要管理员 / PawnIO | 常见情况 |
|---|---|---|---|
| CPU 封装、各核心 | LibreHardwareMonitor + PawnIO | 是 | 标准权限或缺少驱动时为空 |
| NVIDIA / AMD / Intel 显卡 | NVAPI / ADL / IGCL | 通常否 | 显卡驱动正常时一般可读 |
| 主板 Super I/O、EC | LibreHardwareMonitor + PawnIO | 是 | 很多笔记本 EC 不向 LHM 暴露温度，提权后也可能为空 |
| NVMe / SATA 硬盘 | LHM Storage / DiskInfoToolkit | 视设备而定 | 部分 NVMe 需要管理员权限 |
| 内存 SPD | LHM Memory | 视设备而定 | 多数笔记本不暴露 |
| 电池 | LHM Battery | 视设备而定 | 多数笔记本不提供电池温度传感器，通常为空 |

**结论**：先点「启用完整监测」再检查主板和 CPU；如果仍然为空，说明这台机器的传感器没有向该接口开放。程序不会伪造读数。

## 快捷键

| 快捷键 | 功能 |
|---|---|
| `Ctrl+1` | 总览 |
| `Ctrl+2` | 全部传感器 |
| `Ctrl+3` | 趋势统计 |
| `Ctrl+4` | 设置 |
| `F5` | 立即刷新 |
| `Ctrl+E` | 导出快照 |

## 数据与隐私

- 自动记录位置：`%LOCALAPPDATA%\TempWatch\logs\tempwatch_YYYYMMDD.csv`
- 设置位置：`%LOCALAPPDATA%\TempWatch\settings.ini`
- 若上述目录不可写，会自动回退到程序目录 `data\`
- 不联网、不上传、不采集账号信息

## 从源码构建

在 Windows 上执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

- 使用 Windows 自带的 .NET Framework 4.8 C# 编译器，不需要安装 .NET SDK。
- 第一次构建会从官方 GitHub Release 下载并校验 LibreHardwareMonitor 0.9.6 和 PawnIO 2.2.0。
- 输出目录：`dist\TempWatch`。
- 生成发布 ZIP：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\package.ps1 -Version 1.0.0
```

GitHub Actions 工作流模板位于 [`ci/github-actions-build.yml`](ci/github-actions-build.yml)。在仓库中复制为 `.github/workflows/build.yml` 并提交（需要 token 具有 `workflow` 权限）后，push / tag 会自动构建并生成 Release 附件。

## 目录结构

```text
TempWatch/
├─ src/TempWatch/           C# 源码（WinForms，.NET Framework 4.8）
├─ assets/                  图标与界面截图
├─ licenses/                MPL-2.0 与 GPL-2.0 许可证文本
├─ ci/                      GitHub Actions 工作流模板
├─ build.ps1                编译脚本
├─ fetch-deps.ps1           下载并校验第三方依赖
├─ package.ps1              打包便携 ZIP
├─ README.md
├─ THIRD-PARTY-NOTICES.md
└─ LICENSE                  MIT
```

运行用的 `TempWatch.exe`、依赖 DLL、`deps/PawnIO_setup.exe` 在 `dist/TempWatch` 或 Release ZIP 中。

## 第三方组件

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) 0.9.6 — MPL-2.0
- [PawnIO](https://github.com/namazso/PawnIO) 2.2.0 — GPL-2.0-or-later（含设备访问例外）
- 详细说明见 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)

## License

应用代码采用 MIT License；LibreHardwareMonitor 与 PawnIO 的许可证和分发说明见 `THIRD-PARTY-NOTICES.md`。
