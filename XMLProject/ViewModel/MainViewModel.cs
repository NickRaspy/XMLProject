using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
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
        private const string AddItemValidationText = "Выберите исходный файл и заполните имя, фамилию, сумму и месяц.";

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
        public ObservableCollection<string> AvailableMonths { get; } = ["january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december"];

        private string _newItemName = "";
        private string _newItemSurname = "";
        private string _newItemAmount = "";
        private string _newItemMonth = "january";

        public string NewItemName { get => _newItemName; set { if (_newItemName == value) return; _newItemName = value ?? ""; OnPropertyChanged(); } }
        public string NewItemSurname { get => _newItemSurname; set { if (_newItemSurname == value) return; _newItemSurname = value ?? ""; OnPropertyChanged(); } }
        public string NewItemAmount { get => _newItemAmount; set { if (_newItemAmount == value) return; _newItemAmount = value ?? ""; OnPropertyChanged(); } }
        public string NewItemMonth { get => _newItemMonth; set { if (_newItemMonth == value) return; _newItemMonth = value ?? "january"; OnPropertyChanged(); } }

        public ICommand RunCommand { get; }
        public ICommand SetSourceFileCommand { get; }
        public ICommand AddItemCommand { get; }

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
            AddItemCommand = new RelayCommand(AddItem);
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
                RefreshFromOutput(output);
            }
            catch (Exception ex)
            {
                ClearCollections();
                _dialog.ShowMessage(ex.Message, ErrorTitle, MessageIcon.Error);
            }
        }

        public void SetSourceFile() => SourceFile = _dialog.OpenFileDialog(XmlFilter) ?? SourceFile;

        public void AddItem()
        {
            try
            {
                if (string.IsNullOrEmpty(SourceFile) ||
                    string.IsNullOrWhiteSpace(_newItemName) ||
                    string.IsNullOrWhiteSpace(_newItemSurname) ||
                    string.IsNullOrWhiteSpace(_newItemAmount) ||
                    string.IsNullOrWhiteSpace(_newItemMonth))
                {
                    _dialog.ShowMessage(AddItemValidationText, ErrorTitle, MessageIcon.Warning);
                    return;
                }

                _payroll.AddItemToPay(SourceFile, _newItemName.Trim(), _newItemSurname.Trim(), _newItemAmount.Trim(), _newItemMonth.Trim());
                var outputPath = Path.Combine(Path.GetDirectoryName(SourceFile) ?? ".", DefaultOutputName);

                ClearCollections();
                RefreshFromOutput(outputPath);

                NewItemName = "";
                NewItemSurname = "";
                NewItemAmount = "";
            }
            catch (Exception ex)
            {
                ClearCollections();
                _dialog.ShowMessage(ex.Message, ErrorTitle, MessageIcon.Error);
            }
        }

        private void RefreshFromOutput(string outputPath)
        {
            _xslt.Transform(SourceFile, RequiredXslt, outputPath);
            _payroll.UpdateEmployeesTotals(outputPath);
            _payroll.UpdatePayTotal(SourceFile);

            foreach (var emp in _payroll.ReadEmployees(outputPath))
                Employees.Add(emp);
            foreach (var kv in _payroll.AggregateByMonth(SourceFile).OrderBy(kv => kv.Key))
                MonthTotals.Add(new MonthTotal { Month = kv.Key, Total = kv.Value });
        }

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