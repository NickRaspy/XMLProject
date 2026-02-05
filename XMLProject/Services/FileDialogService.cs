using System.Windows;
using Microsoft.Win32;

namespace XMLProject.Services
{
    public enum MessageIcon
    {
        None,
        Information,
        Warning,
        Error
    }

    public interface IDialogService
    {
        string? OpenFileDialog(string filter);
        string? SaveFileDialog(string filter, string defaultName = "");
        void ShowMessage(string message, string title, MessageIcon icon = MessageIcon.None);
    }

    public class FileDialogService : IDialogService
    {
        private const string GetFileDialogTitle = "Выберите файл";
        private const string SaveFileDialogTitle = "Выберите место сохранения файла";
        public string? OpenFileDialog(string filter)
        {
            var dialog = new OpenFileDialog
            {
                Title = GetFileDialogTitle,
                Filter = filter
            };
        
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }
    
        public string? SaveFileDialog(string filter, string defaultName = "")
        {
            var dialog = new SaveFileDialog
            {
                Title = SaveFileDialogTitle,
                FileName = defaultName,
                Filter = filter
            };
        
            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public void ShowMessage(string message, string title, MessageIcon icon = MessageIcon.None)
        {
            var image = icon switch
            {
                MessageIcon.Information => MessageBoxImage.Information,
                MessageIcon.Warning => MessageBoxImage.Warning,
                MessageIcon.Error => MessageBoxImage.Error,
                _ => MessageBoxImage.None
            };
            MessageBox.Show(message, title, MessageBoxButton.OK, image);
        }
    }
}