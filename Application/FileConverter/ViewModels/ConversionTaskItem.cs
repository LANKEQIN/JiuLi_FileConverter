// <copyright file="ConversionTaskItem.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ViewModels
{
    using System;
    using System.ComponentModel;
    using System.IO;
    using System.Windows.Media;


    using CommunityToolkit.Mvvm.ComponentModel;
    using CommunityToolkit.Mvvm.Input;

    using FileConverter.ConversionJobs;

    public enum ConversionTaskState
    {
        Pending,
        Queued,
        Converting,
        Done,
        Failed,
        Canceled,
    }

    /// <summary>
    /// 转换列表中的单个任务项。
    /// </summary>
    public class ConversionTaskItem : ObservableObject
    {
        private static readonly Brush PendingStatusBrush = CreateFrozenBrush("#64748B");
        private static readonly Brush ActiveStatusBrush = CreateFrozenBrush("#F97316");
        private static readonly Brush DoneStatusBrush = CreateFrozenBrush("#059669");
        private static readonly Brush FailedStatusBrush = CreateFrozenBrush("#DC2626");
        private static readonly Brush CanceledStatusBrush = CreateFrozenBrush("#94A3B8");

        private readonly Action<ConversionTaskItem> removeAction;
        private readonly string inputCategory;

        private OutputType targetOutputType;
        private ConversionTaskState status = ConversionTaskState.Pending;
        private double progress;
        private string errorMessage = string.Empty;
        private bool isEditable = true;
        private bool cancelRequested;
        private ConversionJob job;
        private RelayCommand removeCommand;
        private RelayCommand cancelCommand;

        public ConversionTaskItem(string inputFilePath, string inputCategory, OutputType targetOutputType, Action<ConversionTaskItem> removeAction)
        {
            this.InputFilePath = inputFilePath;
            this.inputCategory = inputCategory;
            this.targetOutputType = targetOutputType;
            this.removeAction = removeAction;

            this.FileName = Path.GetFileName(inputFilePath);
            this.SourceDirectory = Path.GetDirectoryName(inputFilePath) ?? string.Empty;

            string extension = Path.GetExtension(inputFilePath);
            this.FileExtensionText = extension.TrimStart('.').ToUpperInvariant();

            this.FileSizeText = this.ComputeFileSizeText(inputFilePath);
            this.CategoryBrush = this.CreateCategoryBrush(inputCategory);
        }

        public event EventHandler StateChanged;

        public string InputFilePath { get; }

        public string FileName { get; }

        public string SourceDirectory { get; }

        public string FileExtensionText { get; }

        public string FileSizeText { get; }

        public string InputCategory => this.inputCategory;

        public string OutputFilePath => this.job != null ? this.job.OutputFilePath : string.Empty;

        public Brush CategoryBrush { get; }

        public OutputType TargetOutputType => this.targetOutputType;

        public string TargetFormatText
        {
            get
            {
                OutputFormatInfo format = FormatCatalog.Find(this.targetOutputType);
                return format != null ? format.DisplayName : this.targetOutputType.ToString().ToUpperInvariant();
            }
        }

        public string TargetDescription
        {
            get
            {
                OutputFormatInfo format = FormatCatalog.Find(this.targetOutputType);
                return format != null ? format.Description : string.Empty;
            }
        }

        public Brush TargetBrush
        {
            get
            {
                OutputFormatInfo format = FormatCatalog.Find(this.targetOutputType);
                return format != null ? format.AccentBrush : ActiveStatusBrush;
            }
        }

        public Brush TargetLightBrush
        {
            get
            {
                OutputFormatInfo format = FormatCatalog.Find(this.targetOutputType);
                return format != null ? format.AccentLightBrush : ActiveStatusBrush;
            }
        }

        public ConversionTaskState Status => this.status;

        public string StatusText
        {
            get
            {
                switch (this.status)
                {
                    case ConversionTaskState.Pending:
                        return "待转换";

                    case ConversionTaskState.Queued:
                        return "排队中";

                    case ConversionTaskState.Converting:
                        return "转换中";

                    case ConversionTaskState.Done:
                        return "已完成";

                    case ConversionTaskState.Failed:
                        return "转换失败";

                    case ConversionTaskState.Canceled:
                        return "已取消";

                    default:
                        return string.Empty;
                }
            }
        }

        public Brush StatusBrush
        {
            get
            {
                switch (this.status)
                {
                    case ConversionTaskState.Queued:
                    case ConversionTaskState.Converting:
                        return ActiveStatusBrush;

                    case ConversionTaskState.Done:
                        return DoneStatusBrush;

                    case ConversionTaskState.Failed:
                        return FailedStatusBrush;

                    case ConversionTaskState.Canceled:
                        return CanceledStatusBrush;

                    default:
                        return PendingStatusBrush;
                }
            }
        }

        public bool IsPending => this.status == ConversionTaskState.Pending;

        public bool IsEditable => this.isEditable;

        public bool IsRemoveVisible => this.isEditable && this.status != ConversionTaskState.Queued && this.status != ConversionTaskState.Converting;

        public bool ShowCancelButton => this.job != null && (this.status == ConversionTaskState.Queued || this.status == ConversionTaskState.Converting);

        public double Progress => this.progress;

        public string ProgressText
        {
            get
            {
                if (this.status == ConversionTaskState.Pending)
                {
                    return string.Empty;
                }

                return string.Format("{0}%", (int)Math.Round(this.progress * 100));
            }
        }

        public string ErrorMessage => this.errorMessage;

        public bool HasError => !string.IsNullOrEmpty(this.errorMessage) && this.status == ConversionTaskState.Failed;

        public RelayCommand RemoveCommand
        {
            get
            {
                if (this.removeCommand == null)
                {
                    this.removeCommand = new RelayCommand(() => this.removeAction(this), () => this.IsRemoveVisible);
                }

                return this.removeCommand;
            }
        }

        public RelayCommand CancelCommand
        {
            get
            {
                if (this.cancelCommand == null)
                {
                    this.cancelCommand = new RelayCommand(this.Cancel, () => this.ShowCancelButton);
                }

                return this.cancelCommand;
            }
        }

        public void SetTargetOutputType(OutputType outputType)
        {
            if (this.status != ConversionTaskState.Pending)
            {
                return;
            }

            if (this.targetOutputType == outputType)
            {
                return;
            }

            this.targetOutputType = outputType;
            this.OnPropertyChanged(nameof(this.TargetOutputType));
            this.OnPropertyChanged(nameof(this.TargetFormatText));
            this.OnPropertyChanged(nameof(this.TargetDescription));
            this.OnPropertyChanged(nameof(this.TargetBrush));
            this.OnPropertyChanged(nameof(this.TargetLightBrush));
        }

        public void SetEditable(bool editable)
        {
            if (this.isEditable == editable)
            {
                return;
            }

            this.isEditable = editable;
            this.OnPropertyChanged(nameof(this.IsEditable));
            this.OnPropertyChanged(nameof(this.IsRemoveVisible));
            this.RemoveCommand.NotifyCanExecuteChanged();
        }

        public void MarkFailed(string message)
        {
            this.SetStatus(ConversionTaskState.Failed, message);
            this.StateChanged?.Invoke(this, EventArgs.Empty);
        }

        public void AttachJob(ConversionJob conversionJob)
        {
            this.job = conversionJob;
            this.cancelRequested = false;
            conversionJob.PropertyChanged += this.Job_PropertyChanged;
            this.UpdateFromJob();
        }

        private void Cancel()
        {
            if (this.job == null)
            {
                return;
            }

            this.cancelRequested = true;
            this.job.Cancel();
        }

        private void Job_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != "State" && e.PropertyName != "Progress" && e.PropertyName != "ErrorMessage")
            {
                return;
            }

            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.Invoke(() => this.UpdateFromJob());
            }
            else
            {
                this.UpdateFromJob();
            }
        }

        private void UpdateFromJob()
        {
            if (this.job == null)
            {
                return;
            }

            switch (this.job.State)
            {
                case ConversionState.Ready:
                case ConversionState.Unknown:
                    this.SetProgress(0);
                    this.SetStatus(ConversionTaskState.Queued, string.Empty);
                    break;

                case ConversionState.InProgress:
                    this.SetProgress(this.job.Progress);
                    this.SetStatus(ConversionTaskState.Converting, string.Empty);
                    break;

                case ConversionState.Done:
                    this.SetProgress(1);
                    this.SetStatus(ConversionTaskState.Done, string.Empty);
                    break;

                case ConversionState.Failed:
                    if (this.cancelRequested)
                    {
                        this.SetStatus(ConversionTaskState.Canceled, string.Empty);
                    }
                    else
                    {
                        this.SetStatus(ConversionTaskState.Failed, this.job.ErrorMessage);
                    }

                    break;
            }

            this.StateChanged?.Invoke(this, EventArgs.Empty);
        }

        private void SetProgress(double value)
        {
            double clamped = Math.Max(0, Math.Min(1, value));
            if (Math.Abs(this.progress - clamped) < 0.0001)
            {
                return;
            }

            this.progress = clamped;
            this.OnPropertyChanged(nameof(this.Progress));
            this.OnPropertyChanged(nameof(this.ProgressText));
        }

        private void SetStatus(ConversionTaskState newStatus, string message)
        {
            bool statusChanged = this.status != newStatus;
            bool errorChanged = this.errorMessage != (message ?? string.Empty);

            this.status = newStatus;
            this.errorMessage = message ?? string.Empty;

            if (statusChanged)
            {
                this.OnPropertyChanged(nameof(this.Status));
                this.OnPropertyChanged(nameof(this.StatusText));
                this.OnPropertyChanged(nameof(this.StatusBrush));
                this.OnPropertyChanged(nameof(this.IsPending));
                this.OnPropertyChanged(nameof(this.ShowCancelButton));
                this.OnPropertyChanged(nameof(this.IsRemoveVisible));
                this.OnPropertyChanged(nameof(this.ProgressText));
                this.RemoveCommand.NotifyCanExecuteChanged();
                this.CancelCommand.NotifyCanExecuteChanged();
            }

            if (errorChanged)
            {
                this.OnPropertyChanged(nameof(this.ErrorMessage));
                this.OnPropertyChanged(nameof(this.HasError));
            }
        }

        private string ComputeFileSizeText(string filePath)
        {
            try
            {
                FileInfo info = new FileInfo(filePath);
                if (!info.Exists)
                {
                    return string.Empty;
                }

                double size = info.Length;
                string[] units = { "B", "KB", "MB", "GB", "TB" };
                int unitIndex = 0;
                while (size >= 1024 && unitIndex < units.Length - 1)
                {
                    size /= 1024;
                    unitIndex++;
                }

                return unitIndex == 0 ? string.Format("{0:0} {1}", size, units[unitIndex]) : string.Format("{0:0.##} {1}", size, units[unitIndex]);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private Brush CreateCategoryBrush(string category)
        {
            switch (category)
            {
                case Helpers.InputCategoryNames.Video:
                    return CreateFrozenBrush("#3B82F6");

                case Helpers.InputCategoryNames.Audio:
                    return CreateFrozenBrush("#F97316");

                case Helpers.InputCategoryNames.Image:
                    return CreateFrozenBrush("#10B981");

                case Helpers.InputCategoryNames.AnimatedImage:
                    return CreateFrozenBrush("#EC4899");

                case Helpers.InputCategoryNames.Document:
                    return CreateFrozenBrush("#8B5CF6");

                default:
                    return CreateFrozenBrush("#64748B");
            }
        }

        private static Brush CreateFrozenBrush(string colorHex)
        {
            SolidColorBrush brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorHex));
            brush.Freeze();
            return brush;
        }
    }
}
