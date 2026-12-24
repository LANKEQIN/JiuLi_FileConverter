// <copyright file="PresetNode.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.ViewModels
{
    using System.Collections.ObjectModel;
    using System.ComponentModel;
    using System.Linq;

    using CommunityToolkit.Mvvm.ComponentModel;

    public abstract class AbstractTreeNode : ObservableObject, IDataErrorInfo
    {
        private PresetFolderNode parent;

        protected AbstractTreeNode(PresetFolderNode parent)
        {
            this.Parent = parent;
        }

#if DEBUG
        protected AbstractTreeNode()
        {
        }
#endif

        public PresetFolderNode Parent
        {
            get => this.parent;
            set
            {
                this.parent = value;
                this.OnPropertyChanged();
            }
        }

        public abstract string Name
        {
            get;
            set;
        }

        public string this[string columnName] => this.Validate(columnName);

        public bool HasError => !string.IsNullOrEmpty(this.Error);

        public string Error
        {
            get
            {
                if (this.Parent == null)
                {
                    // This is the root folder. Don't check rules on this specific folder.
                    return string.Empty;
                }

                string errorString = this.Validate("Name");
                if (!string.IsNullOrEmpty(errorString))
                {
                    return errorString;
                }

                errorString = this.Validate("OutputFileNameTemplate");
                if (!string.IsNullOrEmpty(errorString))
                {
                    return errorString;
                }

                return string.Empty;
            }
        }

        protected virtual string Validate(string propertyName)
        {
            // Return error message if there is an error, else return empty or null string.
            switch (propertyName)
            {
                case "Name":
                {
                    if (string.IsNullOrEmpty(this.Name))
                    {
                        return "预设名称不能为空。";
                    }

                    if (this.Name.Contains(";"))
                    {
                        return "预设名称不能包含字符 ';'。";
                    }

                    if (this.Name.Contains("/"))
                    {
                        return "预设名称不能包含字符 '/'。";
                    }

                    if (this.Parent != null)
                    {
                        int count = this.Parent.Children.Count(node => node.Name == this.Name);
                        if (count > 1)
                        {
                            return "预设名称已被使用。";
                        }
                    }
                }

                break;
            }

            return string.Empty;
        }
    }

    public class PresetNode : AbstractTreeNode
    {
        public PresetNode(ConversionPreset preset, PresetFolderNode parent) : base(parent)
        {
            this.Preset = preset;
        }

#if DEBUG
        public PresetNode() : base()
        {
        }
#endif

        public ConversionPreset Preset
        {
            get;
#if DEBUG
            set;
#endif
        }

        public override string Name
        {
            get => this.Preset.ShortName;

            set
            {
                this.Preset.ShortName = value;
                this.OnPropertyChanged();
                this.OnPropertyChanged(nameof(this.HasError));
            }
        }

        public string OutputFileNameTemplate
        {
            get => this.Preset.OutputFileNameTemplate;

            set
            {
                this.Preset.OutputFileNameTemplate = value;
                this.OnPropertyChanged();
            }
        }

        protected override string Validate(string propertyName)
        {
            string error = base.Validate(propertyName);
            if (!string.IsNullOrEmpty(error))
            {
                return error;
            }

            // Return error message if there is an error, else return empty or null string.
            switch (propertyName)
            {
                case "OutputFileNameTemplate":
                    {
                        string sampleOutputFilePath = this.Preset.GenerateOutputFilePath(FileConverter.Properties.Resources.OutputFileNameTemplateSample, 1, 3);
                        if (string.IsNullOrEmpty(sampleOutputFilePath))
                        {
                            return "输出文件名模板不能生成空路径。";
                        }

                        if (!PathHelpers.IsPathValid(sampleOutputFilePath))
                        {
                            // Diagnostic to feedback purpose.
                            // Drive letter.
                            if (!PathHelpers.IsPathDriveLetterValid(sampleOutputFilePath))
                            {
                                return "输出文件名模板必须指定根路径（例如 c:\\，可使用 (p) 引用输入文件路径）。";
                            }

                            // File name.
                            string filename = PathHelpers.GetFileName(sampleOutputFilePath);
                            if (filename == null)
                            {
                                return "输出文件名不能为空（可使用 (f) 引用输入文件名）。";
                            }

                            char[] invalidFileNameChars = System.IO.Path.GetInvalidFileNameChars();
                            for (int index = 0; index < invalidFileNameChars.Length; index++)
                            {
                                if (filename.Contains(invalidFileNameChars[index]))
                                {
                                    return "输出文件名不能包含字符 '" + invalidFileNameChars[index] + "'。";
                                }
                            }

                            // Directory names.
                            string path = sampleOutputFilePath.Substring(3, sampleOutputFilePath.Length - 3 - filename.Length);
                            char[] invalidPathChars = System.IO.Path.GetInvalidPathChars();
                            for (int index = 0; index < invalidPathChars.Length; index++)
                            {
                                if (string.IsNullOrEmpty(path))
                                {
                                    return "输出目录名不能为空（可使用 (d0)、(d1)……引用输入文件所在的上级目录）。";
                                }

                                if (path.Contains(invalidPathChars[index]))
                                {
                                    return "输出目录名不能包含字符 '" + invalidPathChars[index] + "'。";
                                }
                            }

                            string[] directories = path.Split('\\');
                            for (int index = 0; index < directories.Length; ++index)
                            {
                                string directoryName = directories[index];
                                if (string.IsNullOrEmpty(directoryName))
                                {
                                    return "输出目录名不能为空（可使用 (d0)、(d1)……引用输入文件所在的上级目录）。";
                                }
                            }

                            return "输出文件名模板无效。";
                        }
                    }

                    break;
            }

            return string.Empty;
        }
    }

    public class PresetFolderNode : AbstractTreeNode
    {
        private string name;
        private ObservableCollection<AbstractTreeNode> children = new ObservableCollection<AbstractTreeNode>();

        public PresetFolderNode(string name, PresetFolderNode parent) : base(parent)
        {
            this.Name = name;
        }

#if DEBUG
        public PresetFolderNode() : base()
        {
        }
#endif

        public override string Name
        {
            get => this.name;

            set
            {
                this.name = value;
                this.OnPropertyChanged();
                this.OnPropertyChanged(nameof(this.HasError));
            }
        }

        public ObservableCollection<AbstractTreeNode> Children
        {
            get => this.children;

            set
            {
                this.children = value;
                this.OnPropertyChanged();
            }
        }

        public bool IsNodeInHierarchy(AbstractTreeNode node, bool recurse)
        {
            Diagnostics.Debug.Assert(node != null, "node != null");
            foreach (ObservableObject child in this.Children)
            {
                if (child == node)
                {
                    return true;
                }

                if (recurse && child is PresetFolderNode subFolder)
                {
                    if (subFolder.IsNodeInHierarchy(node, true))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
