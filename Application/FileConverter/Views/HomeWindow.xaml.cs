// <copyright file="HomeWindow.xaml.cs" company="AAllard">License: http://www.gnu.org/licenses/gpl.html GPL version 3.</copyright>

namespace FileConverter.Views
{
    using System.ComponentModel;
    using System.Windows;

    using FileConverter.ViewModels;

    public partial class HomeWindow : Window
    {
        public HomeWindow()
        {
            this.InitializeComponent();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            HomeViewModel viewModel = this.DataContext as HomeViewModel;
            if (viewModel != null && viewModel.IsConverting)
            {
                MessageBoxResult result = MessageBox.Show(
                    this,
                    "文件正在转换中，退出将中止正在进行的转换，确定要退出吗？",
                    "玖狸文件转换器",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }

                viewModel.StopConversion();
            }

            base.OnClosing(e);
        }

        private void HomeWindow_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void HomeWindow_Drop(object sender, DragEventArgs e)
        {
            HomeViewModel viewModel = this.DataContext as HomeViewModel;
            string[] paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (viewModel != null && paths != null)
            {
                viewModel.AddFiles(paths);
            }

            e.Handled = true;
        }
    }
}
