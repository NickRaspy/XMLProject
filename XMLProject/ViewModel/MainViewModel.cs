using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using XMLProject.Commands;
using XMLProject.Models;
using XMLProject.Services;

namespace XMLProject.ViewModel
{
    public class MonthTotal
    {
        public string Month { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        private const string XmlFilter = "XML (*.xml)|*.xml";
        private const string TestFile = "Data/Data1.xml";
        private const string RequiredXslt = "Employees.xslt";
        private const string DefaultOutputName = "Employees_output.xml";

        private const string ErrorTitle = "Ошибка";
        private const string NoFileText = "Отсутствует файл XML.";

        private readonly IXsltTransformer _xslt;
        private readonly IPayrollService _payroll;
        private readonly IDialogService _dialog;

        public event PropertyChangedEventHandler? PropertyChanged;

        private string _sourceFile = "";

        public string SourceFile
        {
            get => _sourceFile;
            set
            {
                if (_sourceFile == value) return;
                
                _sourceFile = value;
                OnPropertyChanged();
            }
        }
        
        public ObservableCollection<EmployeeDto> Employees { get; private set; } = [];
        public ObservableCollection<MonthTotal> MonthTotals { get; private set; } = [];

        public ICommand RunCommand { get; }
        public ICommand SetSourceFileCommand { get; }

        public MainViewModel(IDialogService dialog, IXsltTransformer xslt, IPayrollService payroll)
        {
            _dialog = dialog ?? throw new ArgumentNullException(nameof(dialog));
            _xslt = xslt ?? throw new ArgumentNullException(nameof(xslt));
            _payroll = payroll ?? throw new ArgumentNullException(nameof(payroll));
#if DEBUG
            SourceFile = TestFile;
#endif
            RunCommand = new RelayCommand(Run);
            SetSourceFileCommand = new RelayCommand(SetSourceFile);
        }

        public void Run()
        {
            try
            {
                if (string.IsNullOrEmpty(SourceFile))
                {
                    _dialog.ShowMessage(NoFileText, ErrorTitle, MessageIcon.Warning);
                    return;
                }

                var output = _dialog.SaveFileDialog(XmlFilter, DefaultOutputName);

                if (string.IsNullOrEmpty(output))
                {
                    return;
                }
                
                ClearCollections();

                _xslt.Transform(SourceFile, RequiredXslt, output);
                _payroll.UpdateEmployeesTotals(output);
                _payroll.UpdatePayTotal(SourceFile);
                
                foreach (var emp in _payroll.ReadEmployees(output))
                {
                    Employees.Add(emp);
                }
                
                foreach (var kv in _payroll.AggregateByMonth(SourceFile).OrderBy(kv => kv.Key))
                {
                    MonthTotals.Add(new MonthTotal { Month = kv.Key, Total = kv.Value });
                }
            }
            catch (Exception ex)
            {
                ClearCollections();
                _dialog.ShowMessage(ex.Message, ErrorTitle, MessageIcon.Error);
            }
        }

        public void SetSourceFile() => SourceFile = _dialog.OpenFileDialog(XmlFilter) ?? SourceFile;

        private void ClearCollections()
        {
            Employees.Clear();
            MonthTotals.Clear();
        }

        private void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}