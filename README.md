# Q-NCM2E

一款 Windows 桌面工具，用于将网易云音乐 `.ncm` 文件转换为常见音频格式（MP3、FLAC、AAC、Opus、WAV）。

> "不是为了折腾格式，只是想把喜欢的音乐好好留下来。"

## 功能

- **拖拽或选择** `.ncm` 文件或文件夹，自动扫描并建立转换队列
- **自动检索** 网易云音乐下载目录位置
- **多格式输出**：保持原始格式、FLAC、MP3、AAC (M4A)、Opus、WAV
- **高级转码设置**：码率、采样率、声道模式、FLAC 压缩级别
- **元数据修复**：写入歌曲信息和封面图片
- **并行转换**：支持 1-4 个任务同时进行
- **递归扫描**：处理子文件夹，可保持原始目录结构
- **拖入即转**：支持从文件资源管理器拖放文件/文件夹
- **跳过已存在**：目标文件已存在时自动跳过

## 截图

| 主界面 | 高级设置 |
|:---:|:---:|
| ![主界面](Ncm2Mp3Desktop/dist/window-main-current.png) | ![高级设置](Ncm2Mp3Desktop/dist/window-advanced-current.png) |

## 系统要求

- Windows x64
- [.NET 10.0](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) 运行时（如使用独立发布版本则无需）
- [ffmpeg](https://ffmpeg.org/)（随发布包附赠）

## 快速开始

1. 从 [Releases](../../releases) 下载最新安装包
2. 安装后运行 Q-NCM2E
3. 将 `.ncm` 文件拖入窗口，或点击「添加文件」「选择文件夹」按钮
4. 点击「开始转换」

### 自行构建

```powershell
# 发布独立可执行文件
.\Ncm2Mp3Desktop\tools\build-release.ps1 -Version "1.0.0"
```

## 技术栈

- **.NET 10.0** / C# / WinForms
- **libncmdump** — 用于解密 `.ncm` 文件的原生库
- **ffmpeg** — 音频转码引擎
- **MSTest** — 单元测试

## 项目结构

```
Ncm2Mp3Desktop/
├── Ncm2Mp3.App/          # WinForms 桌面应用
│   ├── Form1.cs          # 主窗口 UI 及交互逻辑
│   └── Program.cs        # 应用入口
├── Ncm2Mp3.Core/         # 核心库
│   ├── ConversionRunner.cs          # 转换引擎
│   ├── ConversionModels.cs          # 数据模型
│   ├── AudioTranscoder.cs           # ffmpeg 转码
│   ├── NativeNcmDump.cs             # libncmdump 互操作
│   ├── NcmFilePlanner.cs            # 文件扫描与队列规划
│   └── CloudMusicDownloadPathLocator.cs  # 网易云路径自动检测
├── Ncm2Mp3.Tests/        # 单元测试
├── dist/                 # 构建输出与截图
├── packaging/            # 安装包脚本 (Inno Setup)
└── tools/                # 构建脚本
```

## 许可

本项目基于 MIT 许可开源。
