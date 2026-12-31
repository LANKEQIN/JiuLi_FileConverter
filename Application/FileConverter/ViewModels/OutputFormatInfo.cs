// <copyright file="OutputFormatInfo.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ViewModels
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// 一个可选的输出格式（格式工厂风格的格式卡片）。
    /// </summary>
    public class OutputFormatInfo
    {
        public OutputFormatInfo(OutputType outputType, string displayName, string description)
        {
            this.OutputType = outputType;
            this.DisplayName = displayName;
            this.Description = description;
        }

        public OutputType OutputType { get; }

        public string DisplayName { get; }

        public string Description { get; }
    }

    /// <summary>
    /// 左侧格式分类（视频 / 音频 / 图片 / 文档）。
    /// </summary>
    public class FormatCategoryInfo
    {
        /// <summary>
        /// glyph 为 Segoe Fluent Icons / Segoe MDL2 Assets 字体中的图标码位。
        /// </summary>
        public FormatCategoryInfo(string key, string title, string glyph)
        {
            this.Key = key;
            this.Title = title;
            this.Glyph = glyph;
            this.Formats = new List<OutputFormatInfo>();
        }

        public string Key { get; }

        public string Title { get; }

        public string Glyph { get; }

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
            FormatCategoryInfo video = new FormatCategoryInfo("Video", "视频转换", "\uE714");
            video.Formats.Add(AddFormat(OutputType.Mp4, "MP4", "通用视频格式"));
            video.Formats.Add(AddFormat(OutputType.Mkv, "MKV", "高清多轨封装"));
            video.Formats.Add(AddFormat(OutputType.Avi, "AVI", "老设备兼容"));
            video.Formats.Add(AddFormat(OutputType.Webm, "WebM", "网页小体积"));
            video.Formats.Add(AddFormat(OutputType.Ogv, "OGV", "开源视频格式"));

            FormatCategoryInfo audio = new FormatCategoryInfo("Audio", "音频转换", "\uE8D6");
            audio.Formats.Add(AddFormat(OutputType.Mp3, "MP3", "通用音频格式"));
            audio.Formats.Add(AddFormat(OutputType.Wav, "WAV", "无损波形音频"));
            audio.Formats.Add(AddFormat(OutputType.Aac, "AAC", "高压缩音频"));
            audio.Formats.Add(AddFormat(OutputType.Flac, "FLAC", "无损压缩音频"));
            audio.Formats.Add(AddFormat(OutputType.Ogg, "OGG", "开源音频格式"));

            FormatCategoryInfo image = new FormatCategoryInfo("Image", "图片转换", "\uE91B");
            image.Formats.Add(AddFormat(OutputType.Jpg, "JPG", "照片压缩"));
            image.Formats.Add(AddFormat(OutputType.Png, "PNG", "透明背景"));
            image.Formats.Add(AddFormat(OutputType.Webp, "WebP", "网页图片"));
            image.Formats.Add(AddFormat(OutputType.Avif, "AVIF", "新一代图片格式"));
            image.Formats.Add(AddFormat(OutputType.Gif, "GIF", "动态图片 / 表情"));
            image.Formats.Add(AddFormat(OutputType.Ico, "ICO", "网站图标"));

            FormatCategoryInfo document = new FormatCategoryInfo("Document", "文档转换", "\uE8A5");
            document.Formats.Add(AddFormat(OutputType.Pdf, "PDF", "Office 文档转 PDF"));
            document.Formats.Add(AddFormat(OutputType.Png, "PNG", "文档转分页图片"));
            document.Formats.Add(AddFormat(OutputType.Jpg, "JPG", "文档转图片"));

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

        private static OutputFormatInfo AddFormat(OutputType outputType, string displayName, string description)
        {
            OutputFormatInfo format = new OutputFormatInfo(outputType, displayName, description);
            if (!FormatByOutputType.ContainsKey(outputType))
            {
                FormatByOutputType.Add(outputType, format);
            }

            return format;
        }
    }
}
