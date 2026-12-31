// <copyright file="HomeViewModel.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ViewModels
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Collections.Specialized;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Windows.Input;

    using CommunityToolkit.Mvvm.ComponentModel;
    using CommunityToolkit.Mvvm.DependencyInjection;
    using CommunityToolkit.Mvvm.Input;

    using FileConverter.ConversionJobs;
    using FileConverter.Services;

    /// <summary>
    /// 格式工厂风格的前端主界面 ViewModel。
    /// </summary>
    public class HomeViewModel : ObservableObject
    {
        private readonly ISettingsService settingsService;
        private readonly INavigationService navigationService;

        private readonly RelayCommand addFilesCommand;
        private readonly RelayCommand addFolderCommand;
        private readonly RelayCommand browseOutputFolderCommand;
        private readonly RelayCommand openOutputFolderCommand;
        private readonly RelayCommand clearTasksCommand;
        private readonly RelayCommand startConversionCommand;
        private readonly RelayCommand stopConversionCommand;
        private readonly RelayCommand showSettingsCommand;
        private readonly RelayCommand showDiagnosticsCommand;
        private readonly RelayCommand toggleExportPanelCommand;
        private readonly RelayCommand resetExportParametersCommand;

        private FormatCategoryInfo selectedCategory;
        private OutputFormatInfo selectedFormat;
        private string outputFolder = string.Empty;
        private string statusMessage = string.Empty;
        private bool isConverting;
        private double overallProgress;
        private ConversionService batchService;
        private List<ConversionTaskItem> currentBatch = new List<ConversionTaskItem>();

        // 每种目标格式各自记住一组本次会话内调整过的导出参数。
        private readonly Dictionary<OutputType, ExportParameterSet> exportParametersByType = new Dictionary<OutputType, ExportParameterSet>();
        private ExportParameterSet exportParameters;
        private bool isExportPanelExpanded = true;

        public HomeViewModel()
        {
            this.settingsService = Ioc.Default.GetRequiredService<ISettingsService>();
            this.navigationService = Ioc.Default.GetRequiredService<INavigationService>();

            this.Tasks = new ObservableCollection<ConversionTaskItem>();
            this.Tasks.CollectionChanged += this.Tasks_CollectionChanged;

            this.Categories = new ObservableCollection<FormatCategoryInfo>(FormatCatalog.AllCategories);
            this.CategoryFormats = new ObservableCollection<OutputFormatInfo>();

            this.addFilesCommand = new RelayCommand(this.AddFiles, () => !this.IsConverting);
            this.addFolderCommand = new RelayCommand(this.AddFolder, () => !this.IsConverting);
            this.browseOutputFolderCommand = new RelayCommand(this.BrowseOutputFolder, () => !this.IsConverting);
            this.openOutputFolderCommand = new RelayCommand(this.OpenOutputFolder, this.CanOpenOutputFolder);
            this.clearTasksCommand = new RelayCommand(this.ClearTasks, this.CanClearTasks);
            this.startConversionCommand = new RelayCommand(this.StartConversion, this.CanStartConversion);
            this.stopConversionCommand = new RelayCommand(this.StopConversion, this.CanStopConversion);
            this.showSettingsCommand = new RelayCommand(() => this.navigationService.Show(Pages.Settings));
            this.showDiagnosticsCommand = new RelayCommand(() => this.navigationService.Show(Pages.Diagnostics));
            this.toggleExportPanelCommand = new RelayCommand(this.ToggleExportPanel, () => !this.IsConverting);
            this.resetExportParametersCommand = new RelayCommand(this.ResetExportParameters, () => !this.IsConverting);

            this.SelectedCategory = this.Categories.Count > 0 ? this.Categories[0] : null;

            // 通过命令行参数（例如把文件拖到 exe 上）传入的文件，打开界面后自动加入列表。
            var application = System.Windows.Application.Current as Application;
            if (application != null && application.InitialFilePaths.Count > 0)
            {
                List<string> initialFiles = application.InitialFilePaths.ToList();
                application.InitialFilePaths.Clear();
                this.AddFiles(initialFiles);
            }
            else
            {
                this.RecalculateSummary();
            }
        }

        public ObservableCollection<FormatCategoryInfo> Categories { get; }

        public ObservableCollection<OutputFormatInfo> CategoryFormats { get; }

        public ObservableCollection<ConversionTaskItem> Tasks { get; }

        public FormatCategoryInfo SelectedCategory
        {
            get => this.selectedCategory;

            set
            {
                if (ReferenceEquals(this.selectedCategory, value) || value == null)
                {
                    return;
                }

                this.selectedCategory = value;
                this.OnPropertyChanged();

                this.CategoryFormats.Clear();
                foreach (OutputFormatInfo format in value.Formats)
                {
                    this.CategoryFormats.Add(format);
                }

                this.SelectedFormat = value.DefaultFormat;
            }
        }

        public OutputFormatInfo SelectedFormat
        {
            get => this.selectedFormat;

            set
            {
                if (ReferenceEquals(this.selectedFormat, value) || value == null)
                {
                    return;
                }

                this.selectedFormat = value;
                this.OnPropertyChanged();

                this.ApplyFormatToPendingTasks(value.OutputType);

                // 导出参数面板跟随当前选中的格式切换。
                this.ExportParameters = this.GetExportParameters(value.OutputType);
            }
        }

        /// <summary>
        /// 当前选中格式对应的导出参数（画质、码率、缩放等），开始转换时应用到所有转为该格式的任务。
        /// </summary>
        public ExportParameterSet ExportParameters
        {
            get => this.exportParameters;

            private set
            {
                if (this.SetProperty(ref this.exportParameters, value))
                {
                    this.OnPropertyChanged(nameof(this.IsExportPanelVisible));
                }
            }
        }

        public bool IsExportPanelVisible => this.ExportParameters != null && this.ExportParameters.HasParameters;

        public bool IsExportPanelExpanded
        {
            get => this.isExportPanelExpanded;

            private set
            {
                if (this.SetProperty(ref this.isExportPanelExpanded, value))
                {
                    this.OnPropertyChanged(nameof(this.ExportPanelToggleText));
                }
            }
        }

        public string ExportPanelToggleText => this.IsExportPanelExpanded ? "收起 ▴" : "展开 ▾";

        public ICommand ToggleExportPanelCommand => this.toggleExportPanelCommand;

        public ICommand ResetExportParametersCommand => this.resetExportParametersCommand;

        public string OutputFolder
        {
            get => this.outputFolder;

            set
            {
                if (this.SetProperty(ref this.outputFolder, value ?? string.Empty))
                {
                    this.RefreshCommands();
                }
            }
        }

        public string StatusMessage
        {
            get => this.statusMessage;

            private set => this.SetProperty(ref this.statusMessage, value);
        }

        public bool IsConverting
        {
            get => this.isConverting;

            private set
            {
                if (this.isConverting == value)
                {
                    return;
                }

                this.isConverting = value;
                this.OnPropertyChanged();
                this.OnPropertyChanged(nameof(this.IsNotConverting));
                this.OnPropertyChanged(nameof(this.StartButtonText));

                foreach (ConversionTaskItem task in this.Tasks)
                {
                    task.SetEditable(!value);
                }

                this.RefreshCommands();
            }
        }

        public bool IsNotConverting => !this.IsConverting;

        public double OverallProgress
        {
            get => this.overallProgress;

            private set
            {
                if (this.SetProperty(ref this.overallProgress, value))
                {
                    this.OnPropertyChanged(nameof(this.OverallProgressText));
                }
            }
        }

        public string OverallProgressText => string.Format("{0}%", (int)Math.Round(this.OverallProgress * 100));

        public bool HasTasks => this.Tasks.Count > 0;

        public bool HasNoTasks => this.Tasks.Count == 0;

        public string TaskCountText => string.Format("共 {0} 个文件", this.Tasks.Count);

        public string StartButtonText
        {
            get
            {
                if (this.IsConverting)
                {
                    return "正在转换…";
                }

                int pendingCount = this.Tasks.Count(task => task.Status == ConversionTaskState.Pending);
                return pendingCount > 0 ? string.Format("开始转换（{0}）", pendingCount) : "开始转换";
            }
        }

        public ICommand AddFilesCommand => this.addFilesCommand;

        public ICommand AddFolderCommand => this.addFolderCommand;

        public ICommand BrowseOutputFolderCommand => this.browseOutputFolderCommand;

        public ICommand OpenOutputFolderCommand => this.openOutputFolderCommand;

        public ICommand ClearTasksCommand => this.clearTasksCommand;

        public ICommand StartConversionCommand => this.startConversionCommand;

        public ICommand StopConversionCommand => this.stopConversionCommand;

        public ICommand ShowSettingsCommand => this.showSettingsCommand;

        public ICommand ShowDiagnosticsCommand => this.showDiagnosticsCommand;

        public void AddFiles(IEnumerable<string> paths)
        {
            if (this.IsConverting || paths == null)
            {
                return;
            }

            int added = 0;
            int ignored = 0;
            foreach (string path in paths)
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    continue;
                }

                if (Directory.Exists(path))
                {
                    foreach (string file in this.EnumerateFolderFiles(path))
                    {
                        if (this.TryAddFile(file))
                        {
                            added++;
                        }
                        else
                        {
                            ignored++;
                        }
                    }

                    continue;
                }

                if (File.Exists(path))
                {
                    if (this.TryAddFile(path))
                    {
                        added++;
                    }
                    else
                    {
                        ignored++;
                    }
                }
                else
                {
                    ignored++;
                }
            }

            this.RecalculateSummary();

            if (added == 0 && ignored > 0)
            {
                this.StatusMessage = "没有添加文件：格式不支持或文件已在列表中。";
            }
            else if (added > 0 && ignored > 0)
            {
                this.StatusMessage = string.Format("已添加 {0} 个文件，已忽略 {1} 个不支持或重复的文件。", added, ignored);
            }
            else if (added > 0)
            {
                this.StatusMessage = string.Format("已添加 {0} 个文件，选择目标格式后点击「开始转换」。", added);
            }
        }

        private void AddFiles()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "选择要转换的文件",
                Multiselect = true,
                Filter = BuildOpenFileFilter(),
            };

            if (dialog.ShowDialog() == true)
            {
                this.AddFiles(dialog.FileNames);
            }
        }

        private void AddFolder()
        {
            using (System.Windows.Forms.FolderBrowserDialog dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "选择要添加的文件夹（将包含子文件夹中的文件）";
                dialog.ShowNewFolderButton = false;

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    this.AddFiles(new[] { dialog.SelectedPath });
                }
            }
        }

        private void BrowseOutputFolder()
        {
            using (System.Windows.Forms.FolderBrowserDialog dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "选择转换后文件的保存位置";
                dialog.ShowNewFolderButton = true;

                if (!string.IsNullOrWhiteSpace(this.OutputFolder) && Directory.Exists(this.OutputFolder.Trim()))
                {
                    dialog.SelectedPath = this.OutputFolder.Trim();
                }

                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    this.OutputFolder = dialog.SelectedPath;
                }
            }
        }

        private void OpenOutputFolder()
        {
            string folder = null;

            if (!string.IsNullOrWhiteSpace(this.OutputFolder) && Directory.Exists(this.OutputFolder.Trim()))
            {
                folder = this.OutputFolder.Trim();
            }
            else
            {
                ConversionTaskItem doneTask = this.Tasks.LastOrDefault(
                    task => task.Status == ConversionTaskState.Done &&
                            !string.IsNullOrEmpty(task.OutputFilePath) &&
                            File.Exists(task.OutputFilePath));
                if (doneTask != null)
                {
                    folder = Path.GetDirectoryName(doneTask.OutputFilePath);
                }
            }

            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", string.Format("\"{0}\"", folder)));
            }
            catch (Exception exception)
            {
                Diagnostics.Debug.LogError("Can't open output folder: " + exception.Message);
            }
        }

        private void ClearTasks()
        {
            if (this.IsConverting)
            {
                return;
            }

            this.Tasks.Clear();
            this.currentBatch.Clear();
            this.RecalculateSummary();
        }

        private void StartConversion()
        {
            if (this.IsConverting)
            {
                return;
            }

            List<ConversionTaskItem> pendingTasks = this.Tasks.Where(task => task.Status == ConversionTaskState.Pending).ToList();
            if (pendingTasks.Count == 0)
            {
                this.StatusMessage = "请先添加需要转换的文件。";
                return;
            }

            if (this.settingsService.Settings == null)
            {
                this.StatusMessage = "无法加载转换配置文件（Settings.default.xml），请检查程序目录。";
                return;
            }

            string outputFolder = this.OutputFolder == null ? string.Empty : this.OutputFolder.Trim();
            if (!string.IsNullOrEmpty(outputFolder))
            {
                bool folderValid = true;
                try
                {
                    folderValid = Path.IsPathRooted(outputFolder) && outputFolder.IndexOfAny(Path.GetInvalidPathChars()) < 0;
                }
                catch (Exception)
                {
                    folderValid = false;
                }

                if (!folderValid)
                {
                    this.StatusMessage = "输出文件夹无效，请点击「浏览」重新选择（应为完整的绝对路径）。";
                    return;
                }
            }

            ConversionService service = new ConversionService(this.settingsService);
            this.currentBatch = new List<ConversionTaskItem>();

            foreach (ConversionTaskItem item in pendingTasks)
            {
                ConversionPreset preset = this.CreatePreset(item, outputFolder);
                if (preset == null)
                {
                    item.MarkFailed("找不到可用的转换预设。");
                    continue;
                }

                try
                {
                    ConversionJob job = ConversionJobFactory.Create(preset, item.InputFilePath);
                    item.AttachJob(job);
                    service.RegisterConversionJob(job);
                    this.currentBatch.Add(item);
                }
                catch (Exception exception)
                {
                    item.MarkFailed(exception.Message);
                }
            }

            if (this.currentBatch.Count == 0)
            {
                this.RecalculateSummary();
                this.StatusMessage = "没有可以转换的任务。";
                return;
            }

            this.batchService = service;
            this.IsConverting = true;
            this.OverallProgress = 0;
            this.RecalculateSummary();

            service.ConversionJobsTerminated += this.BatchService_ConversionJobsTerminated;
            service.ConvertFilesAsync();
        }

        public void StopConversion()
        {
            if (!this.IsConverting)
            {
                return;
            }

            foreach (ConversionTaskItem item in this.currentBatch)
            {
                if (item.Status == ConversionTaskState.Queued || item.Status == ConversionTaskState.Converting)
                {
                    item.CancelCommand.Execute(null);
                }
            }

            this.StatusMessage = "正在停止转换…";
        }

        private ConversionPreset CreatePreset(ConversionTaskItem item, string outputFolder)
        {
            OutputType outputType = item.TargetOutputType;
            ConversionPreset basePreset = this.FindBasePreset(outputType, item.InputCategory);

            ConversionPreset preset;
            if (basePreset != null)
            {
                // 克隆一份预设，避免修改共享的用户设置。
                preset = new ConversionPreset(basePreset.FullName, basePreset);
            }
            else
            {
                preset = new ConversionPreset("To " + outputType, outputType);
                preset.OutputFileNameTemplate = "(p)(f)";
            }

            // 用主界面上调整过的导出参数覆盖预设默认值。
            this.GetExportParameters(outputType).ApplyTo(preset);

            if (!string.IsNullOrEmpty(outputFolder))
            {
                string template = preset.OutputFileNameTemplate;
                if (string.IsNullOrEmpty(template))
                {
                    template = "(p)(f)";
                }

                template = template.Replace("(p)", string.Empty);
                preset.OutputFileNameTemplate = outputFolder.TrimEnd('\\', '/') + "\\" + template;
            }

            return preset;
        }

        private ConversionPreset FindBasePreset(OutputType outputType, string inputCategory)
        {
            Settings settings = this.settingsService.Settings;
            if (settings == null)
            {
                return null;
            }

            if (outputType == OutputType.Png && inputCategory == Helpers.InputCategoryNames.Document)
            {
                return settings.GetPresetFromName("To Png (paged)");
            }

            ConversionPreset preset = settings.GetPresetFromName("To " + outputType);
            if (preset != null)
            {
                return preset;
            }

            return settings.ConversionPresets.FirstOrDefault(candidate => candidate.OutputType == outputType);
        }

        private ExportParameterSet GetExportParameters(OutputType outputType)
        {
            ExportParameterSet parameters;
            if (!this.exportParametersByType.TryGetValue(outputType, out parameters))
            {
                parameters = new ExportParameterSet(outputType, this.FindBasePreset(outputType, null));
                this.exportParametersByType.Add(outputType, parameters);
            }

            return parameters;
        }

        private void ToggleExportPanel()
        {
            this.IsExportPanelExpanded = !this.IsExportPanelExpanded;
        }

        private void ResetExportParameters()
        {
            if (this.ExportParameters != null)
            {
                this.ExportParameters.Reset();
                this.StatusMessage = "导出参数已恢复为设置工厂中的默认值。";
            }
        }

        private void BatchService_ConversionJobsTerminated(object sender, ConversionJobsTerminatedEventArgs e)
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            Action action = () =>
            {
                ConversionService service = sender as ConversionService;
                if (service != null)
                {
                    service.ConversionJobsTerminated -= this.BatchService_ConversionJobsTerminated;
                }

                this.batchService = null;
                this.IsConverting = false;
                this.RecalculateSummary();
            };

            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                dispatcher.Invoke(action);
            }
            else
            {
                action();
            }
        }

        private void ApplyFormatToPendingTasks(OutputType outputType)
        {
            foreach (ConversionTaskItem task in this.Tasks)
            {
                if (task.Status == ConversionTaskState.Pending &&
                    Helpers.IsOutputTypeCompatibleWithCategory(outputType, task.InputCategory))
                {
                    task.SetTargetOutputType(outputType);
                }
            }
        }

        private bool TryAddFile(string filePath)
        {
            string extension = Path.GetExtension(filePath);
            if (string.IsNullOrEmpty(extension))
            {
                return false;
            }

            extension = extension.TrimStart('.').ToLowerInvariant();
            string category = Helpers.GetExtensionCategory(extension);
            bool isSupported = category != Helpers.InputCategoryNames.Misc ||
                               Array.IndexOf(Helpers.CompatibleInputExtensions, extension) >= 0;
            if (!isSupported)
            {
                return false;
            }

            if (this.Tasks.Any(task => string.Equals(task.InputFilePath, filePath, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            OutputType targetOutputType = FormatCatalog.GetDefaultOutputType(category);
            if (this.SelectedFormat != null &&
                Helpers.IsOutputTypeCompatibleWithCategory(this.SelectedFormat.OutputType, category))
            {
                targetOutputType = this.SelectedFormat.OutputType;
            }

            ConversionTaskItem item = new ConversionTaskItem(filePath, category, targetOutputType, this.RemoveTask);
            item.StateChanged += this.Task_StateChanged;
            this.Tasks.Add(item);
            return true;
        }

        private IEnumerable<string> EnumerateFolderFiles(string folderPath)
        {
            IEnumerable<string> files;
            try
            {
                files = Directory.EnumerateFiles(folderPath, "*.*", SearchOption.AllDirectories).ToList();
            }
            catch (Exception)
            {
                files = Enumerable.Empty<string>();
            }

            return files;
        }

        private void RemoveTask(ConversionTaskItem item)
        {
            if (this.IsConverting)
            {
                return;
            }

            item.StateChanged -= this.Task_StateChanged;
            this.Tasks.Remove(item);
            this.currentBatch.Remove(item);
            this.RecalculateSummary();
        }

        private void Task_StateChanged(object sender, EventArgs e)
        {
            this.RecalculateSummary();
        }

        private void Tasks_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (ConversionTaskItem item in e.OldItems)
                {
                    item.StateChanged -= this.Task_StateChanged;
                }
            }

            this.RecalculateSummary();
        }

        private void RecalculateSummary()
        {
            int pending = 0;
            int done = 0;
            int failed = 0;
            int canceled = 0;

            foreach (ConversionTaskItem task in this.Tasks)
            {
                switch (task.Status)
                {
                    case ConversionTaskState.Pending:
                        pending++;
                        break;

                    case ConversionTaskState.Done:
                        done++;
                        break;

                    case ConversionTaskState.Failed:
                        failed++;
                        break;

                    case ConversionTaskState.Canceled:
                        canceled++;
                        break;
                }
            }

            if (this.IsConverting)
            {
                double sum = 0;
                int batchDone = 0;
                int batchFailed = 0;
                int finished = 0;

                foreach (ConversionTaskItem task in this.currentBatch)
                {
                    if (task.Status == ConversionTaskState.Done)
                    {
                        batchDone++;
                        finished++;
                        sum += 1;
                    }
                    else if (task.Status == ConversionTaskState.Failed)
                    {
                        batchFailed++;
                        finished++;
                        sum += 1;
                    }
                    else if (task.Status == ConversionTaskState.Canceled)
                    {
                        finished++;
                        sum += 1;
                    }
                    else
                    {
                        sum += task.Progress;
                    }
                }

                this.OverallProgress = this.currentBatch.Count > 0 ? Math.Min(1, sum / this.currentBatch.Count) : 0;
                this.StatusMessage = string.Format(
                    "正在转换：{0} / {1} 个文件（成功 {2}，失败 {3}）",
                    finished,
                    this.currentBatch.Count,
                    batchDone,
                    batchFailed);
            }
            else
            {
                if (this.Tasks.Count == 0)
                {
                    this.OverallProgress = 0;
                    this.StatusMessage = "把文件拖进窗口，或点击「添加文件」，选好格式后一键开始转换。";
                }
                else if (pending > 0)
                {
                    this.OverallProgress = 0;
                    this.StatusMessage = string.Format("共 {0} 个文件，其中 {1} 个待转换。", this.Tasks.Count, pending);
                }
                else
                {
                    this.OverallProgress = 1;
                    string message = string.Format("转换结束：成功 {0} 个", done);
                    if (failed > 0)
                    {
                        message += string.Format("，失败 {0} 个", failed);
                    }

                    if (canceled > 0)
                    {
                        message += string.Format("，已取消 {0} 个", canceled);
                    }

                    this.StatusMessage = message + "。";
                }
            }

            this.OnPropertyChanged(nameof(this.TaskCountText));
            this.OnPropertyChanged(nameof(this.StartButtonText));
            this.OnPropertyChanged(nameof(this.HasTasks));
            this.OnPropertyChanged(nameof(this.HasNoTasks));
            this.OnPropertyChanged(nameof(this.OverallProgressText));
            this.RefreshCommands();
        }

        private bool CanClearTasks()
        {
            return !this.IsConverting && this.Tasks.Count > 0;
        }

        private bool CanStartConversion()
        {
            return !this.IsConverting && this.Tasks.Any(task => task.Status == ConversionTaskState.Pending);
        }

        private bool CanStopConversion()
        {
            return this.IsConverting;
        }

        private bool CanOpenOutputFolder()
        {
            if (!string.IsNullOrWhiteSpace(this.OutputFolder) && Directory.Exists(this.OutputFolder.Trim()))
            {
                return true;
            }

            return this.Tasks.Any(
                task => task.Status == ConversionTaskState.Done &&
                        !string.IsNullOrEmpty(task.OutputFilePath) &&
                        File.Exists(task.OutputFilePath));
        }

        private void RefreshCommands()
        {
            this.addFilesCommand.NotifyCanExecuteChanged();
            this.addFolderCommand.NotifyCanExecuteChanged();
            this.browseOutputFolderCommand.NotifyCanExecuteChanged();
            this.openOutputFolderCommand.NotifyCanExecuteChanged();
            this.clearTasksCommand.NotifyCanExecuteChanged();
            this.startConversionCommand.NotifyCanExecuteChanged();
            this.stopConversionCommand.NotifyCanExecuteChanged();
            this.toggleExportPanelCommand.NotifyCanExecuteChanged();
            this.resetExportParametersCommand.NotifyCanExecuteChanged();
        }

        private static string BuildOpenFileFilter()
        {
            string supported = string.Join(";", Helpers.CompatibleInputExtensions.Select(extension => "*." + extension));
            return "所有支持的格式|" + supported + "|所有文件|*.*";
        }
    }
}
