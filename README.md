# 温巡 · TempWatch

一个 Windows 桌面温度监测小应用：集中显示 CPU、显卡、主板、硬盘、内存和电池的温度，并提供实时曲线、本次运行统计和按日 CSV 记录。

![温度总览](assets/screenshot-overview.png)

## 直接运行

1. 解压整个 `TempWatch` 文件夹，**不要只复制 `TempWatch.exe`**。DLL 和 `deps` 文件夹是传感器读取所需组件。
2. 双击 `TempWatch.exe`。程序为便携版，无需安装。
3. 首次运行点右上角或侧栏底部的「启用完整监测」：
   - 在 UAC 弹窗中允许管理员权限；
   - 按提示安装 PawnIO 传感器驱动（安装包已放在 `deps\PawnIO_setup.exe`）；
   - 安装完成后程序自动重启，CPU / 主板温度即可读取。
4. 不安装驱动也可以正常查看显卡等无需底层驱动的传感器。

> 程序未做商业代码签名，Windows SmartScreen 首次运行可能提示；确认文件来自本仓库后，选择「更多信息 → 仍要运行」。不要从第三方转载链接下载。

### 权限说明

| 部件 | 数据来源 | 是否需要管理员 / PawnIO |
|---|---|---|
| CPU 封装、各核心 | LibreHardwareMonitor + PawnIO | 是 |
| NVIDIA / AMD / Intel 显卡 | NVAPI / ADL / IGCL | 通常否 |
| 主板 Super I/O、EC | LibreHardwareMonitor + PawnIO | 是 |
| NVMe / SATA 硬盘 | LHM Storage / DiskInfoToolkit | 视设备而定 |
| 内存 SPD | LHM Memory | 视设备而定 |
| 电池 | LHM Battery | 视设备而定 |

不是每台电脑都暴露所有传感器。笔记本、虚拟机、受企业安全策略限制的设备可能只显示部分数据；程序不会把读取失败当成 0°C。

## 功能

- 6 类部件总览卡片：CPU、GPU、主板、硬盘、内存、电池
- 全部温度传感器按硬件分组，显示当前值、温度条和状态
- 1 / 5 / 15 / 30 分钟趋势曲线
- 本次运行最低 / 平均 / 最高统计
- 自动按日保存 CSV：`%LOCALAPPDATA%\TempWatch\logs\`
  - 若该目录不可写，自动回退到程序目录 `data\logs\`
- 一键导出当前快照 CSV
- 可调刷新间隔：1 / 2 / 5 / 10 秒
- 深色高 DPI 界面，窗口可缩放
- 单实例运行，关闭时释放传感器资源

## 快捷键

| 快捷键 | 功能 |
|---|---|
| `Ctrl+1` | 总览 |
| `Ctrl+2` | 全部传感器 |
| `Ctrl+3` | 趋势统计 |
| `Ctrl+4` | 设置 |
| `F5` | 立即刷新 |
| `Ctrl+E` | 导出快照 |

## 从源码构建

在 Windows 上执行：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

构建使用 Windows 自带的 .NET Framework 4.8 C# 编译器，不需要安装 .NET SDK。第一次构建会从官方 GitHub Release 下载并校验 LibreHardwareMonitor 0.9.6 和 PawnIO 2.2.0，输出目录为 `dist\TempWatch`。

生成便携压缩包：

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\package.ps1 -Version 1.0.0
```

GitHub Actions 工作流模板位于 `ci/github-actions-build.yml`。在仓库中把它复制为 `.github/workflows/build.yml` 并提交（需要 token 具有 `workflow` 权限）后，push / tag 会自动构建；推送 `v1.0.0` 标签会自动生成 release 附件。

## 目录结构

```text
TempWatch/
├─ TempWatch.exe
├─ TempWatch.exe.config
├─ LibreHardwareMonitorLib.dll
├─ ...（传感器依赖 DLL）
├─ deps/
│  └─ PawnIO_setup.exe
└─ licenses/
   ├─ MPL-2.0.txt
   └─ GPL-2.0.txt
```

## 第三方组件

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) 0.9.6 — MPL-2.0
- [PawnIO](https://github.com/namazso/PawnIO) 2.2.0 — GPL-2.0-or-later（含设备访问例外）
- 详细说明见 `THIRD-PARTY-NOTICES.md`

本应用不上传任何温度数据；CSV 和设置只写入本机。

## License

应用代码采用 MIT License；LibreHardwareMonitor 与 PawnIO 的许可证和分发说明见 `THIRD-PARTY-NOTICES.md`。
