// <copyright file="OutputFormatInfo.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.Windows;
    using System.Windows.Media;

    /// <summary>
    /// 一个可选的输出格式（格式工厂风格的格式卡片）。
    /// </summary>
    public class OutputFormatInfo
    {
        public OutputFormatInfo(OutputType outputType, string displayName, string description, string badge, string colorHex)
        {
            this.OutputType = outputType;
            this.DisplayName = displayName;
            this.Description = description;
            this.Badge = badge;

            Color color = (Color)ColorConverter.ConvertFromString(colorHex);
            SolidColorBrush accentBrush = new SolidColorBrush(color);
            accentBrush.Freeze();
            this.AccentBrush = accentBrush;

            SolidColorBrush accentLightBrush = new SolidColorBrush(Color.FromArgb(30, color.R, color.G, color.B));
            accentLightBrush.Freeze();
            this.AccentLightBrush = accentLightBrush;
        }

        public OutputType OutputType { get; }

        public string DisplayName { get; }

        public string Description { get; }

        public string Badge { get; }

        public bool HasBadge => !string.IsNullOrEmpty(this.Badge);

        public Brush AccentBrush { get; }

        public Brush AccentLightBrush { get; }
    }

    /// <summary>
    /// 左侧格式分类（视频 / 音频 / 图片 / 文档）。
    /// </summary>
    public class FormatCategoryInfo
    {
        public FormatCategoryInfo(string key, string title, string subtitle, string glyph, string colorStartHex, string colorEndHex)
        {
            this.Key = key;
            this.Title = title;
            this.Subtitle = subtitle;
            this.Glyph = glyph;

            Color start = (Color)ColorConverter.ConvertFromString(colorStartHex);
            Color end = (Color)ColorConverter.ConvertFromString(colorEndHex);

            SolidColorBrush accentBrush = new SolidColorBrush(start);
            accentBrush.Freeze();
            this.AccentBrush = accentBrush;

            LinearGradientBrush gradientBrush = new LinearGradientBrush(start, end, new Point(0, 0), new Point(1, 1));
            gradientBrush.Freeze();
            this.AccentGradient = gradientBrush;

            this.Formats = new List<OutputFormatInfo>();
        }

        public string Key { get; }

        public string Title { get; }

        public string Subtitle { get; }

        public string Glyph { get; }

        public Brush AccentBrush { get; }

        public Brush AccentGradient { get; }

        public List<OutputFormatInfo> Formats { get; }

        public OutputFormatInfo DefaultFormat => this.Formats.Count > 0 ? this.Formats[0] : null;
    }

    /// <summary>
    /// 格式目录：把 OutputType 映射到界面上的分类与格式卡片。
    /// </summary>
    public static class FormatCatalog
    {
        private static readonly List<FormatCategoryInfo> Categories = new List<FormatCategoryInfo>();
        private static readonly Dictionary<OutputType, OutputFormatInfo> FormatByOutputType = new Dictionary<OutputType, OutputFormatInfo>();

        static FormatCatalog()
        {
            FormatCategoryInfo video = new FormatCategoryInfo("Video", "视频转换", "MP4 · MKV · AVI · WebM", "视", "#5A9BFF", "#2B5CE6");
            video.Formats.Add(AddFormat(OutputType.Mp4, "MP4", "通用视频格式", "推荐", "#FF6B35"));
            video.Formats.Add(AddFormat(OutputType.Mkv, "MKV", "高清多轨封装", "高清", "#7C3AED"));
            video.Formats.Add(AddFormat(OutputType.Avi, "AVI", "老设备兼容", string.Empty, "#2563EB"));
            video.Formats.Add(AddFormat(OutputType.Webm, "WebM", "网页小体积", "省空间", "#059669"));
            video.Formats.Add(AddFormat(OutputType.Ogv, "OGV", "开源视频格式", string.Empty, "#0891B2"));

            FormatCategoryInfo audio = new FormatCategoryInfo("Audio", "音频转换", "MP3 · WAV · FLAC · AAC", "音", "#FFB020", "#F97316");
            audio.Formats.Add(AddFormat(OutputType.Mp3, "MP3", "通用音频格式", "推荐", "#F97316"));
            audio.Formats.Add(AddFormat(OutputType.Wav, "WAV", "无损波形音频", "无损", "#0EA5E9"));
            audio.Formats.Add(AddFormat(OutputType.Aac, "AAC", "高压缩音频", "高效", "#3B82F6"));
            audio.Formats.Add(AddFormat(OutputType.Flac, "FLAC", "无损压缩音频", "HiFi", "#8B5CF6"));
            audio.Formats.Add(AddFormat(OutputType.Ogg, "OGG", "开源音频格式", string.Empty, "#10B981"));

            FormatCategoryInfo image = new FormatCategoryInfo("Image", "图片转换", "JPG · PNG · WebP · GIF", "图", "#34D399", "#059669");
            image.Formats.Add(AddFormat(OutputType.Jpg, "JPG", "照片压缩", "推荐", "#F97316"));
            image.Formats.Add(AddFormat(OutputType.Png, "PNG", "透明背景", "无损", "#0EA5E9"));
            image.Formats.Add(AddFormat(OutputType.Webp, "WebP", "网页图片", "省空间", "#22C55E"));
            image.Formats.Add(AddFormat(OutputType.Avif, "AVIF", "新一代图片格式", "新", "#8B5CF6"));
            image.Formats.Add(AddFormat(OutputType.Gif, "GIF", "动态图片 / 表情", "热门", "#EC4899"));
            image.Formats.Add(AddFormat(OutputType.Ico, "ICO", "网站图标", string.Empty, "#6366F1"));

            FormatCategoryInfo document = new FormatCategoryInfo("Document", "文档转换", "PDF · 文档转图片", "文", "#A78BFA", "#6D28D9");
            document.Formats.Add(AddFormat(OutputType.Pdf, "PDF", "Office 文档转 PDF", "推荐", "#EF4444"));
            document.Formats.Add(AddFormat(OutputType.Png, "PNG", "文档转分页图片", "分页", "#0EA5E9"));
            document.Formats.Add(AddFormat(OutputType.Jpg, "JPG", "文档转图片", string.Empty, "#F97316"));

            Categories.Add(video);
            Categories.Add(audio);
            Categories.Add(image);
            Categories.Add(document);
        }

        public static IReadOnlyList<FormatCategoryInfo> AllCategories => Categories;

        public static OutputFormatInfo Find(OutputType outputType)
        {
            OutputFormatInfo format;
            if (FormatByOutputType.TryGetValue(outputType, out format))
            {
                return format;
            }

            return null;
        }

        public static OutputType GetDefaultOutputType(string inputCategory)
        {
            switch (inputCategory)
            {
                case Helpers.InputCategoryNames.Video:
                    return OutputType.Mp4;

                case Helpers.InputCategoryNames.Audio:
                    return OutputType.Mp3;

                case Helpers.InputCategoryNames.Image:
                    return OutputType.Jpg;

                case Helpers.InputCategoryNames.AnimatedImage:
                    return OutputType.Gif;

                case Helpers.InputCategoryNames.Document:
                    return OutputType.Pdf;

                default:
                    return OutputType.Mp4;
            }
        }

        private static OutputFormatInfo AddFormat(OutputType outputType, string displayName, string description, string badge, string colorHex)
        {
            OutputFormatInfo format = new OutputFormatInfo(outputType, displayName, description, badge, colorHex);
            if (!FormatByOutputType.ContainsKey(outputType))
            {
                FormatByOutputType.Add(outputType, format);
            }

            return format;
        }
    }
}
