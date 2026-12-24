# File Converter

## Description

**File Converter** is a very simple tool which allows you to convert and compress one or several file(s) using the context menu of windows explorer.

![File Converter Usage](Resources/FileConverterUsage.gif)

You can download it here: [file-converter.io](https://file-converter.io/?from=readme.md).

You can find more information about what's in File converter and how to use it on the [wiki](https://github.com/Tichau/FileConverter/wiki).

## 图形界面（格式工厂风格前端）

本仓库在原版基础上新增了一个类似「格式工厂」的独立前端界面，不需要右键菜单也能完成转换。

### 启动方式

* 直接双击 `FileConverter.exe`，会打开「玖狸文件转换器 · 格式转换工作台」主界面。
* 也可以把文件或文件夹拖到 `FileConverter.exe` 图标上启动，界面打开后会自动把文件加入转换列表。

### 使用步骤

1. 在左侧选择转换类型：**视频转换 / 音频转换 / 图片转换 / 文档转换**。
2. 在顶部点选目标格式卡片，选中的格式会自动应用到列表中所有待转换的兼容文件。
3. 把文件拖进窗口，或点击「添加文件」「添加文件夹」加入待转换文件；列表支持单条移除和清空。
4. 按需设置输出目录：留空时输出到原文件所在文件夹，也可以点「浏览…」指定目录，或点「打开文件夹」直达输出位置。
5. 点击橙色「开始转换」按钮批量转换，列表会显示每条任务的状态和进度，底部显示总进度；转换中可点击单条任务的「停」或「停止转换」取消任务。
6. 顶部「设置」会打开原版的预设设置窗口，「运行日志」可查看转换诊断信息。

### 支持的输出格式

| 分类 | 输出格式 |
| --- | --- |
| 视频转换 | MP4、MKV、AVI、WebM、OGV |
| 音频转换 | MP3、WAV、AAC、FLAC、OGG |
| 图片转换 | JPG、PNG、WebP、AVIF、GIF、ICO |
| 文档转换 | PDF、PNG（分页）、JPG |

> 说明：Office 文档（doc/docx/ppt/pptx/xls/xlsx 等）的转换依赖本机安装 Microsoft Office，这是原项目已有的机制；GIF、PDF 等转换使用内置的 ffmpeg / Ghostscript。原版的右键菜单转换命令行入口仍然保留。

### 构建与运行

构建 `FileConverter` 项目（Debug|x64）并在输出目录生成可直接运行的 `FileConverter.exe`：

```powershell
& "C:\Program Files (x86)\Microsoft Visual Studio\18\BuildTools\MSBuild\Current\Bin\MSBuild.exe" `
  "Application\FileConverter\FileConverter.csproj" `
  /p:Configuration=Debug /p:Platform=x64 /p:SolutionDir=D:\JiuLi_FileConverter\
```

构建产物位于 `Application\FileConverter\bin\x64\Debug\FileConverter.exe`，无需安装即可直接运行（未写入注册表时会自动从程序目录读取 `Settings.default.xml`）。

构建环境补充说明：

* 仓库根目录新增了 `Directory.Build.props` / `Directory.Build.targets` / `SkipSatelliteAssemblies.targets`，用于在未安装 .NET Framework 4.8 开发人员工具包时通过 NuGet 引用程序集完成编译，并在缺少 `al.exe` 时跳过各语言卫星资源程序集（此时原版设置窗口等界面为英文，新主界面为中文）。
* 安装 .NET Framework 4.8 Developer Pack 后会自动恢复正常的多语言资源生成。

## Donate

File Converter is a personal open source project started in 2014. I have put hundreds of hours adding, refining and tuning File Converter with the goal of making the conversion and compression of files an easy task for everyone.

You can help me by [contributing to the project](https://github.com/Tichau/FileConverter/wiki#contribute), by [making a donation](https://www.paypal.com/donate/?cmd=_donations&business=3BDWQTYTTA3D8&item_name=File+Converter+Donations&currency_code=EUR&Z3JncnB0=) or just by [saying thanks](https://saythanks.io/to/Tichau) :).

## Troubleshooting

If you encounter any problem with File Converter, you can:

* See the already known problems in the [troubleshooting section of the documentation](https://github.com/Tichau/FileConverter/wiki/Troubleshooting).
* Or report an issue on the [bug tracker](https://github.com/Tichau/FileConverter/issues).

## Setup development environment

### Requirements

For File Converter and its explorer extension:

* Visual Studio 2022

For the installer:

* [Wix 5](http://wixtoolset.org/) (will be installed by nuget)
  * [Community Visual Studio Extension](https://marketplace.visualstudio.com/items?itemName=FireGiant.FireGiantHeatWaveDev17)
* [Windows SDK Signing Tools for Desktop Apps](https://developer.microsoft.com/fr-fr/windows/downloads/windows-10-sdk)

## Thanks

Thanks to all the contributors of File Converter project.

### Localization

* Thanks to **Khidreal** and **hugok79** for the Portuguese localization.
* Thanks to **Marhc** for the Brazilian localization.
* Thanks to **Chachak** for the Spanish localization.
* Thanks to **Davide** for the Italian localization.
* Thanks to **nikotschierske** for the German localization.
* Thanks to **Snoopy1866** for the Simplified Chinese localization.
* Thanks to **MayaC0re** for the Turkish localization.
* Thanks to **vishveshjain** for the Hindi localization.
* Thanks to **Mahmoud0Sultan** for the Arabic localization.
* Thanks to **Sedimentary-Rock**, **NeKoOuO** and **PeterDaveHello** for the Traditional Chinese localization.
* Thanks to **CrisBalGreece** for the Greek localization.
* Thanks to **AshiVered** for the Hebrew localization.
* Thanks to **MrHero118** and **Mehrdad32** for the Persian localization.
* Thanks to **crnobog69** for the Serbian localizations.
* Thanks to **oogamiyuta** for the Japanese localization.
* Thanks to **AidyTheWeird** for the Czech localization.
* Thanks to **Alanimdeo** for the Korean localization.
* Thanks to **vrykolakas166** and **thaovd** for the Vietnamese localization.
* Thanks to **iliamak** for the Russian localization.
* Thanks to **itsmefdil** for the Indonesian localization.
* Thanks to **hamzaharoon1314** for the Urdu localization.
* Thanks to **Zyvrec7** and **stohlferenc** for the Hungarian localization.
* Thanks to **Maerek** and **MrPrince419** for the Polish localization.
* Thanks to **rkalitta** for the Swedish localization.

## Middlewares

File converter uses the following middlewares:

**ffmpeg** (v8.0.1) as file conversion software.
Thanks to ffmpeg devs for this awesome open source file conversion tool. [Web site link](https://ffmpeg.org)

**ImageMagick** (v14.10) as image edition and conversion software.
Thanks to image magick devs for this awesome open source image edition software suite.  [Web site link](http://imagemagick.net)
And thanks to dlemstra for the C# wrapper of this software. [Github link](https://github.com/ImageMagick/ImageMagick)

**Ghostscript** (10.02.1) as pdf edition software.
Thanks to ghostscript devs. [Download link](https://www.ghostscript.com/download/gsdnld.html)

**SharpShell** to easily create windows context menu extensions.
Thanks to Dave Kerr for his work on SharpShell. [GitHub link](https://github.com/dwmkerr/sharpshell)

**Ripper** and **yeti.mmedia** for CD Audio extraction.
Thanks to Idael Cardoso for his work on CD Audio ripper. [Code project link](https://www.codeproject.com/Articles/5458/C-Sharp-Ripper)

**Markdown.XAML** for markdown rendering in the wpf application.
Thanks to Bevan Arps for his work on Markdown.XAML. [GitHub link](https://github.com/theunrepentantgeek/Markdown.XAML)

**WpfAnimatedGif** for animated gif rendering in the wpf application.
Thanks to Thomas Levesque for his work on WpfAnimatedGif. [GitHub link](https://github.com/XamlAnimatedGif/WpfAnimatedGif)

## License

File Converter is licensed under the GPL version 3 License.
For more information check the LICENSE.md file in your installation folder or the [gnu website](https://www.gnu.org/licenses/gpl.html).
