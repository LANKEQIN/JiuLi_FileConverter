// <copyright file="ExportParameters.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Globalization;
    using System.Linq;

    using CommunityToolkit.Mvvm.ComponentModel;

    using FileConverter.ConversionJobs;
    using FileConverter.Controls;

    /// <summary>
    /// 下拉框中的一个选项。
    /// </summary>
    public class ExportOption
    {
        public ExportOption(object value, string label)
        {
            this.Value = value;
            this.Label = label;
        }

        public object Value { get; }

        public string Label { get; }
    }

    /// <summary>
    /// 某个目标格式在主界面上可调的导出参数（剪辑软件导出面板风格）。
    /// 初始值取自设置工厂中的预设，修改只作用于本次转换，不会写回设置。
    /// </summary>
    public class ExportParameterSet : ObservableObject
    {
        // 这些码率对应 ffmpeg 转换器内部的查表值，不能随意填写。
        private static readonly int[] AacBitrates = { 460, 340, 256, 224, 192, 155, 128, 112, 96, 80, 64, 48, 32, 16 };
        private static readonly int[] Mp3Bitrates = { 245, 225, 190, 175, 165, 130, 115, 100, 85, 65 };
        private static readonly int[] OggBitrates = { 500, 320, 256, 224, 192, 160, 128, 112, 96, 80, 64, 48, 32 };

        private static readonly int[] ChannelValues = { 0, 1, 2, 6 };
        private static readonly string[] ChannelLabels = { "保持原样", "单声道", "立体声", "5.1 环绕" };

        private static readonly int[] RotationValues = { 0, 90, 180, 270 };
        private static readonly string[] RotationLabels = { "不旋转", "顺时针 90°", "180°", "逆时针 90°" };

        private static readonly string[] SpeedLabels = { "极快", "超快", "很快", "较快", "快", "中等", "慢", "较慢", "很慢" };

        private static readonly double[] ScaleValues = { 0.25, 0.5, 0.75, 1, 1.25, 1.5, 2 };
        private static readonly int[] FramesPerSecondValues = { 5, 10, 12, 15, 20, 24, 25, 30 };

        private readonly List<ExportOption> scaleOptions = new List<ExportOption>();
        private readonly List<int> framesPerSecondOptions = new List<int>();

        private int quality;
        private VideoEncodingSpeed encodingSpeed;
        private double scale;
        private int rotation;
        private int framesPerSecond;
        private bool enableAudio;
        private int bitrate;
        private EncodingMode audioEncodingMode;
        private int channels;

        public ExportParameterSet(OutputType outputType, ConversionPreset defaultPreset)
        {
            this.OutputType = outputType;
            this.DefaultPreset = defaultPreset;
            this.DefineOptions();
            this.Reset();
        }

        public OutputType OutputType { get; }

        public ConversionPreset DefaultPreset { get; }

        public bool HasParameters =>
            this.HasQuality || this.HasEncodingSpeed || this.HasScale || this.HasRotation ||
            this.HasFramesPerSecond || this.HasAudioToggle || this.HasBitrate ||
            this.HasEncodingMode || this.HasChannels;

        public bool HasVideo { get; private set; }

        public bool HasQuality { get; private set; }

        public bool HasEncodingSpeed { get; private set; }

        public bool HasScale { get; private set; }

        public bool HasRotation { get; private set; }

        public bool HasFramesPerSecond { get; private set; }

        public bool HasAudioToggle { get; private set; }

        public bool HasBitrate { get; private set; }

        public bool HasEncodingMode { get; private set; }

        public bool HasChannels { get; private set; }

        public int QualityMinimum { get; private set; }

        public int QualityMaximum { get; private set; }

        public string ScaleLabel => this.HasVideo ? "画面缩放" : "尺寸缩放";

        // 视频类格式使用 Video* 键，图片类格式使用 Image* 键。
        private string QualityKey => this.HasVideo ? ConversionPreset.ConversionSettingKeys.VideoQuality : ConversionPreset.ConversionSettingKeys.ImageQuality;

        private string ScaleKey => this.HasVideo ? ConversionPreset.ConversionSettingKeys.VideoScale : ConversionPreset.ConversionSettingKeys.ImageScale;

        private string RotationKey => this.HasVideo ? ConversionPreset.ConversionSettingKeys.VideoRotation : ConversionPreset.ConversionSettingKeys.ImageRotation;

        public IReadOnlyList<int> BitrateOptions { get; private set; } = Array.Empty<int>();

        public IReadOnlyList<ExportOption> EncodingModeOptions { get; private set; } = Array.Empty<ExportOption>();

        public IReadOnlyList<ExportOption> EncodingSpeedOptions { get; } = BuildOptions(ConversionJob_FFMPEG.VideoEncodingSpeeds, SpeedLabels);

        public IReadOnlyList<ExportOption> RotationOptions { get; } = BuildOptions(RotationValues, RotationLabels);

        public IReadOnlyList<ExportOption> ChannelOptions { get; } = BuildOptions(ChannelValues, ChannelLabels);

        public IReadOnlyList<ExportOption> ScaleOptions => this.scaleOptions;

        public IReadOnlyList<int> FramesPerSecondOptions => this.framesPerSecondOptions;

        public bool AudioBitrateEnabled => !this.HasAudioToggle || this.EnableAudio;

        public int Quality
        {
            get => this.quality;
            set => this.SetProperty(ref this.quality, value);
        }

        public VideoEncodingSpeed EncodingSpeed
        {
            get => this.encodingSpeed;
            set => this.SetProperty(ref this.encodingSpeed, value);
        }

        public double Scale
        {
            get => this.scale;
            set => this.SetProperty(ref this.scale, value);
        }

        public int Rotation
        {
            get => this.rotation;
            set => this.SetProperty(ref this.rotation, value);
        }

        public int FramesPerSecond
        {
            get => this.framesPerSecond;
            set => this.SetProperty(ref this.framesPerSecond, value);
        }

        public bool EnableAudio
        {
            get => this.enableAudio;
            set => this.SetProperty(ref this.enableAudio, value);
        }

        public int Bitrate
        {
            get => this.bitrate;
            set => this.SetProperty(ref this.bitrate, value);
        }

        public EncodingMode AudioEncodingMode
        {
            get => this.audioEncodingMode;
            set => this.SetProperty(ref this.audioEncodingMode, value);
        }

        public int Channels
        {
            get => this.channels;
            set => this.SetProperty(ref this.channels, value);
        }

        /// <summary>
        /// 面板收起时显示的一行参数摘要。
        /// </summary>
        public string Summary
        {
            get
            {
                if (!this.HasParameters)
                {
                    return "该格式无需额外参数";
                }

                List<string> parts = new List<string>();
                if (this.HasQuality)
                {
                    parts.Add("画质 " + this.Quality);
                }

                if (this.HasEncodingSpeed)
                {
                    parts.Add(this.EncodingSpeedOptions.First(option => Equals(option.Value, this.EncodingSpeed)).Label);
                }

                if (this.HasScale)
                {
                    parts.Add((this.HasVideo ? "画面 " : "尺寸 ") + FormatScale(this.Scale));
                }

                if (this.HasRotation && this.Rotation != 0)
                {
                    parts.Add(this.RotationOptions.First(option => Equals(option.Value, this.Rotation)).Label);
                }

                if (this.HasFramesPerSecond)
                {
                    parts.Add(this.FramesPerSecond + " 帧/秒");
                }

                if (this.HasAudioToggle)
                {
                    parts.Add(this.EnableAudio ? "保留音频" : "去除音频");
                }

                if (this.HasBitrate && (!this.HasAudioToggle || this.EnableAudio))
                {
                    parts.Add(this.Bitrate + " kbps");
                }

                if (this.HasEncodingMode)
                {
                    parts.Add(EncodingModeToLabel(this.AudioEncodingMode));
                }

                if (this.HasChannels && this.Channels > 0)
                {
                    parts.Add(this.ChannelOptions.First(option => Equals(option.Value, this.Channels)).Label);
                }

                return string.Join(" · ", parts);
            }
        }

        /// <summary>
        /// 恢复为设置工厂中的预设值。
        /// </summary>
        public void Reset()
        {
            ConversionPreset source = this.DefaultPreset ?? new ConversionPreset("export", this.OutputType);

            if (this.HasQuality)
            {
                int quality = source.GetSettingsValue<int>(this.QualityKey);
                this.Quality = Math.Max(this.QualityMinimum, Math.Min(this.QualityMaximum, quality));
            }

            if (this.HasEncodingSpeed)
            {
                this.EncodingSpeed = source.GetSettingsValue<VideoEncodingSpeed>(ConversionPreset.ConversionSettingKeys.VideoEncodingSpeed);
            }

            if (this.HasScale)
            {
                double scale = source.GetSettingsValue<float>(this.ScaleKey);
                this.Scale = EnsureScaleOption(scale);
            }

            if (this.HasRotation)
            {
                int rotation = (int)source.GetSettingsValue<float>(this.RotationKey);
                this.Rotation = RotationValues.Contains(rotation) ? rotation : 0;
            }

            if (this.HasFramesPerSecond)
            {
                this.FramesPerSecond = EnsureFramesPerSecondOption(source.GetSettingsValue<int>(ConversionPreset.ConversionSettingKeys.VideoFramesPerSecond));
            }

            if (this.HasAudioToggle)
            {
                this.EnableAudio = source.GetSettingsValue<bool>(ConversionPreset.ConversionSettingKeys.EnableAudio);
            }

            if (this.HasBitrate)
            {
                int bitrate = source.GetSettingsValue<int>(ConversionPreset.ConversionSettingKeys.AudioBitrate);
                this.Bitrate = Nearest(this.BitrateOptions, bitrate);
            }

            if (this.HasEncodingMode)
            {
                this.AudioEncodingMode = source.GetSettingsValue<EncodingMode>(ConversionPreset.ConversionSettingKeys.AudioEncodingMode);
            }

            if (this.HasChannels)
            {
                int channels = source.GetSettingsValue<int>(ConversionPreset.ConversionSettingKeys.AudioChannelCount);
                this.Channels = ChannelValues.Contains(channels) ? channels : 0;
            }
        }

        /// <summary>
        /// 把当前参数写入用于本次转换的预设副本（只写入该预设支持的项）。
        /// </summary>
        public void ApplyTo(ConversionPreset preset)
        {
            if (preset == null)
            {
                return;
            }

            if (this.HasQuality)
            {
                this.Apply(preset, this.QualityKey, this.Quality);
            }

            if (this.HasEncodingSpeed)
            {
                this.Apply(preset, ConversionPreset.ConversionSettingKeys.VideoEncodingSpeed, this.EncodingSpeed.ToString());
            }

            if (this.HasScale)
            {
                this.Apply(preset, this.ScaleKey, this.Scale);
            }

            if (this.HasRotation)
            {
                this.Apply(preset, this.RotationKey, this.Rotation);
            }

            if (this.HasFramesPerSecond)
            {
                this.Apply(preset, ConversionPreset.ConversionSettingKeys.VideoFramesPerSecond, this.FramesPerSecond);
            }

            if (this.HasAudioToggle)
            {
                this.Apply(preset, ConversionPreset.ConversionSettingKeys.EnableAudio, this.EnableAudio);
            }

            if (this.HasBitrate)
            {
                this.Apply(preset, ConversionPreset.ConversionSettingKeys.AudioBitrate, this.Bitrate);
            }

            if (this.HasEncodingMode)
            {
                this.Apply(preset, ConversionPreset.ConversionSettingKeys.AudioEncodingMode, this.AudioEncodingMode.ToString());
            }

            if (this.HasChannels)
            {
                this.Apply(preset, ConversionPreset.ConversionSettingKeys.AudioChannelCount, this.Channels);
            }
        }

        protected override void OnPropertyChanged(PropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.PropertyName == nameof(this.EnableAudio))
            {
                this.OnPropertyChanged(nameof(this.AudioBitrateEnabled));
            }

            if (e.PropertyName != nameof(this.Summary))
            {
                this.OnPropertyChanged(nameof(this.Summary));
            }
        }

        private static string FormatScale(double scale)
        {
            return (scale * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        private static string EncodingModeToLabel(EncodingMode mode)
        {
            switch (mode)
            {
                case EncodingMode.Mp3VBR:
                    return "VBR 动态码率";

                case EncodingMode.Mp3CBR:
                    return "CBR 固定码率";

                case EncodingMode.Wav8:
                    return "8 位";

                case EncodingMode.Wav16:
                    return "16 位";

                case EncodingMode.Wav24:
                    return "24 位";

                case EncodingMode.Wav32:
                    return "32 位";

                default:
                    return mode.ToString();
            }
        }

        private static IReadOnlyList<ExportOption> BuildOptions<T>(T[] values, string[] labels)
        {
            return values.Select((value, index) => new ExportOption(value, labels[index])).ToList();
        }

        private static int Nearest(IReadOnlyList<int> options, int value)
        {
            return options.OrderBy(option => Math.Abs(option - value)).First();
        }

        private double EnsureScaleOption(double scale)
        {
            if (!this.scaleOptions.Any(option => Equals(option.Value, scale)))
            {
                this.scaleOptions.Add(new ExportOption(scale, FormatScale(scale)));
                this.scaleOptions.Sort((a, b) => Comparer<double>.Default.Compare((double)a.Value, (double)b.Value));
            }

            return scale;
        }

        private int EnsureFramesPerSecondOption(int framesPerSecond)
        {
            if (framesPerSecond < 1)
            {
                framesPerSecond = 15;
            }

            if (!this.framesPerSecondOptions.Contains(framesPerSecond))
            {
                this.framesPerSecondOptions.Add(framesPerSecond);
                this.framesPerSecondOptions.Sort();
            }

            return framesPerSecond;
        }

        private void Apply(ConversionPreset preset, string key, object value)
        {
            if (preset.IsRelevantSetting(key))
            {
                preset.SetSettingsValue(key, Convert.ToString(value, CultureInfo.InvariantCulture));
            }
        }

        private void DefineOptions()
        {
            switch (this.OutputType)
            {
                case OutputType.Mp4:
                case OutputType.Mkv:
                    this.HasVideo = true;
                    this.HasQuality = true;
                    this.QualityMinimum = 0;
                    this.QualityMaximum = 51;
                    this.HasEncodingSpeed = true;
                    this.HasScale = true;
                    this.HasRotation = true;
                    this.HasAudioToggle = true;
                    this.HasBitrate = true;
                    this.BitrateOptions = AacBitrates;
                    break;

                case OutputType.Avi:
                    this.HasVideo = true;
                    this.HasQuality = true;
                    this.QualityMinimum = 0;
                    this.QualityMaximum = 31;
                    this.HasScale = true;
                    this.HasRotation = true;
                    this.HasAudioToggle = true;
                    this.HasBitrate = true;
                    this.BitrateOptions = Mp3Bitrates;
                    break;

                case OutputType.Webm:
                    this.HasVideo = true;
                    this.HasQuality = true;
                    this.QualityMinimum = 0;
                    this.QualityMaximum = 63;
                    this.HasScale = true;
                    this.HasRotation = true;
                    this.HasAudioToggle = true;
                    this.HasBitrate = true;
                    this.BitrateOptions = OggBitrates;
                    break;

                case OutputType.Ogv:
                    this.HasVideo = true;
                    this.HasQuality = true;
                    this.QualityMinimum = 0;
                    this.QualityMaximum = 10;
                    this.HasScale = true;
                    this.HasRotation = true;
                    this.HasAudioToggle = true;
                    this.HasBitrate = true;
                    this.BitrateOptions = OggBitrates;
                    break;

                case OutputType.Gif:
                    this.HasVideo = true;
                    this.HasScale = true;
                    this.HasRotation = true;
                    this.HasFramesPerSecond = true;
                    break;

                case OutputType.Mp3:
                    this.HasBitrate = true;
                    this.BitrateOptions = Mp3Bitrates;
                    this.HasEncodingMode = true;
                    this.EncodingModeOptions = new[] { new ExportOption(EncodingMode.Mp3VBR, "VBR 动态码率"), new ExportOption(EncodingMode.Mp3CBR, "CBR 固定码率") };
                    this.HasChannels = true;
                    break;

                case OutputType.Wav:
                    this.HasEncodingMode = true;
                    this.EncodingModeOptions = new[]
                    {
                        new ExportOption(EncodingMode.Wav8, "8 位"),
                        new ExportOption(EncodingMode.Wav16, "16 位"),
                        new ExportOption(EncodingMode.Wav24, "24 位"),
                        new ExportOption(EncodingMode.Wav32, "32 位"),
                    };
                    this.HasChannels = true;
                    break;

                case OutputType.Aac:
                    this.HasBitrate = true;
                    this.BitrateOptions = AacBitrates;
                    this.HasChannels = true;
                    break;

                case OutputType.Ogg:
                    this.HasBitrate = true;
                    this.BitrateOptions = OggBitrates;
                    this.HasChannels = true;
                    break;

                case OutputType.Flac:
                    this.HasChannels = true;
                    break;

                case OutputType.Jpg:
                case OutputType.Webp:
                case OutputType.Avif:
                    this.HasQuality = true;
                    this.QualityMinimum = 0;
                    this.QualityMaximum = 100;
                    this.HasScale = true;
                    this.HasRotation = true;
                    break;

                case OutputType.Png:
                    this.HasScale = true;
                    this.HasRotation = true;
                    break;
            }

            this.scaleOptions.AddRange(ScaleValues.Select(scale => new ExportOption(scale, FormatScale(scale))));
            this.framesPerSecondOptions.AddRange(FramesPerSecondValues);
        }
    }
}
