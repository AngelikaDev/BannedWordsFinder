using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Forms;
using BannedWordsFinder.Services;
using MessageBox = System.Windows.Forms.MessageBox;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using TextBox = System.Windows.Controls.TextBox;


namespace BannedWordsFinder
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private string bannedWordsFilePath;
        private readonly IFileProcessor _fileProcessor;
        private List<string> _bannedWords;
        private CancellationTokenSource _cancellationTokenSource;
        private ManualResetEvent _pauseEvent;

        private bool _isPaused;
        private bool _isSearching;


        public bool IsSearching
        {
            get => _isSearching;
            set
            {
                _isSearching = value;
                OnPropertyChanged();
            }
        }
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public MainWindow() : this(new FileProcessor()){}
        public MainWindow(IFileProcessor fileProcessor)
        {
            InitializeComponent();
            _fileProcessor = fileProcessor;
            _bannedWords = new List<string>();
            _cancellationTokenSource = new CancellationTokenSource();
            _pauseEvent = new ManualResetEvent(true);
            _isPaused = false;

            SetDefaultText(txtBannedWordsFile);
            SetDefaultText(txtSearchPath);

            txtBannedWordsFile.Text = txtBannedWordsFile.Tag.ToString();
            txtBannedWordsFile.Foreground = Brushes.Gray;

            txtSearchPath.Text = txtSearchPath.Tag.ToString();
            txtSearchPath.Foreground = Brushes.Gray;
        }

        private void SetDefaultText(TextBox textBox)
        {
            textBox.Text = textBox.Tag.ToString();
            textBox.Foreground = Brushes.Gray;
        }
        private void btnSelectBannedWordsFile_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
                Title = "Выберите файл с запрещенными словами"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                bannedWordsFilePath = openFileDialog.FileName;
                txtBannedWordsFile.Text = bannedWordsFilePath;
                btnLoadBannedWords.IsEnabled = true;
            }
        }


        private async void btnLoadBannedWords_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string filePath = txtBannedWordsFile.Text.Trim();

                if (string.IsNullOrWhiteSpace(filePath))
                {
                    MessageBox.Show("Пожалуйста, введите путь к файлу.");
                    return;
                }

                if (File.Exists(filePath))
                {
                    _bannedWords = await ReadLinesAsync(filePath).ConfigureAwait(false);
                    Dispatcher.Invoke(() => MessageBox.Show("Список запрещённых слов загружен."));
                    
                }
                else
                {
                    Dispatcher.Invoke(() => MessageBox.Show("Файл не найден."));
                }
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => MessageBox.Show($"Ошибка при загрузке файла: {ex.Message}"));
            }
        }


        public static async Task<List<string>> ReadLinesAsync(string path)
        {
            var lines = new List<string>();
            using (var reader = new StreamReader(path))
            {
                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync().ConfigureAwait(false);
                    if (line != null)
                    {
                        lines.Add(line);
                    }
                }
            }
            return lines;
        }

        private async void btnStartSearch_Click(object sender, RoutedEventArgs e)
        {
            if (_bannedWords.Count == 0)
            {
                MessageBox.Show("Сначала загрузите список запрещённых слов.");
                return;
            }
            btnStartSearch.IsEnabled = false;
            lstFoundFiles.Items.Clear();
            progressBar.Value = 0;
            _cancellationTokenSource = new CancellationTokenSource();
            _isPaused = false;
            _isSearching = true;


            var progress = new Progress<int>(value => Dispatcher.Invoke(()=> progressBar.Value = value));

            try
            {
                string searchPath = txtSearchPath.Text.Trim();
                if (string.IsNullOrWhiteSpace(searchPath))
                {
                    MessageBox.Show("Пожалуйста, введите путь для поиска.");
                    return;
                }

                await _fileProcessor.SearchInDrive(searchPath, _bannedWords, _cancellationTokenSource.Token, progress, AddFoundFileToList, _pauseEvent)
                    .ConfigureAwait(false);

                Dispatcher.Invoke(() => MessageBox.Show("Поиск завершён."));
            }
            catch (OperationCanceledException)
            {
                Dispatcher.Invoke(() => MessageBox.Show("Поиск был приостановлен."));
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() => MessageBox.Show($"Произошла ошибка: {ex.Message}"));
            }
            finally
            {
                btnStartSearch.IsEnabled = true;
                lstFoundFiles.Items.Clear();
                _isSearching = false;
            }
        }

        private void btnPause_Click(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                if (!_isPaused)
                {
                    _isPaused = true;
                    _pauseEvent.Reset(); 
                    MessageBox.Show("Поиск приостановлен. Нажмите 'Старт', чтобы продолжить.");
                }
                else
                {
                    MessageBox.Show("Поиск уже приостановлен.");
                }
            }
            else
            {
                MessageBox.Show("Поиск не запущен.");
            }
        }

        private void btnResume_Click(object sender, RoutedEventArgs e)
        {
            if (_isPaused)
            {
                _isPaused = false;
                _pauseEvent.Set(); 
                MessageBox.Show("Поиск возобновлён.");
            }
            else
            {
                MessageBox.Show("Поиск не приостановлен.");
            }
        }
        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                _cancellationTokenSource.Cancel();
                MessageBox.Show("Поиск остановлен.");
                _isPaused = false;
                _isSearching = false;
            }
            else
            {
                MessageBox.Show("Поиск не запущен.");
            }
        }

       
        private void AddFoundFileToList(string filePath)
        {
            Dispatcher.Invoke(() =>
            {
                lstFoundFiles.Items.Add(filePath);

                if (lstFoundFiles.Items.Count > 0)
                {
                    lstFoundFiles.ScrollIntoView(lstFoundFiles.Items[lstFoundFiles.Items.Count - 1]);
                }
            });
        }


        private void txtBannedWordsFile_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtBannedWordsFile.Text == txtBannedWordsFile.Tag.ToString())
            {
                txtBannedWordsFile.Text = "";
                txtBannedWordsFile.Foreground = Brushes.Black;
            }
        }

        private void txtBannedWordsFile_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBannedWordsFile.Text))
            {
                txtBannedWordsFile.Text = txtBannedWordsFile.Tag.ToString();
                txtBannedWordsFile.Foreground = Brushes.Gray;
                SetDefaultText(txtBannedWordsFile);
            }
        }

        private void txtSearchPath_GotFocus(object sender, RoutedEventArgs e)
        {
            if (txtSearchPath.Text == txtSearchPath.Tag.ToString())
            {
                txtSearchPath.Text = "";
                txtSearchPath.Foreground = Brushes.Black;
            }
        }

        private void txtSearchPath_LostFocus(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtSearchPath.Text))
            {
                txtSearchPath.Text = txtSearchPath.Tag.ToString();
                txtSearchPath.Foreground = Brushes.Gray;
                SetDefaultText(txtSearchPath);
            }
        }
        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
            {
                folderBrowserDialog.Description = "Выберите папку для поиска";
                if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    txtSearchPath.Text = folderBrowserDialog.SelectedPath;
                }
            }
        }

        private void progressBar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (progressBar.Value >= 0 && progressBar.Value <= 100)
            {
                Console.WriteLine($"Текущий прогресс: {progressBar.Value}%");
            }
        }

        private void lstFoundFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstFoundFiles.SelectedItem != null)
            {
                string selectedFile = lstFoundFiles.SelectedItem.ToString();
                MessageBox.Show($"Выбранный файл: {selectedFile}");
            }
        }

        private void txtBannedWordsFile_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBannedWordsFile.Text) ||
        txtBannedWordsFile.Text == txtBannedWordsFile.Tag.ToString())
            {
                
                btnLoadBannedWords.IsEnabled = false;
            }
            else
            {
               
                btnLoadBannedWords.IsEnabled = true;
            }
        }
        [STAThread]
        public static void Main2(string[] args)
        {
            bool silentMode = args.Length > 0 && args[0].Equals("silent", StringComparison.OrdinalIgnoreCase);
            if (silentMode)
            {
                
                RunInSilentMode(args);
            }
            else
            {
                
                var app = new System.Windows.Application();
                app.Run(new MainWindow());
            }
        }

        private static void RunInSilentMode(string[] args)
        {
            string bannedWordsFilePath = null;
            string searchPath = null;

           
            foreach (var arg in args)
            {
                if (arg.StartsWith("bannedWordsFilePath=", StringComparison.OrdinalIgnoreCase))
                {
                    bannedWordsFilePath = arg.Substring("bannedWordsFilePath=".Length);
                }
                else if (arg.StartsWith("searchPath=", StringComparison.OrdinalIgnoreCase))
                {
                    searchPath = arg.Substring("searchPath=".Length);
                }
            }

            if (string.IsNullOrWhiteSpace(bannedWordsFilePath) || string.IsNullOrWhiteSpace(searchPath))
            {
                Console.WriteLine("Ошибка: необходимо указать пути к файлам с запрещенными словами и папке для поиска.");
                return;
            }

            var fileProcessor = new FileProcessor();
            var bannedWords = ReadLinesAsync(bannedWordsFilePath).GetAwaiter().GetResult();

            var cts = new CancellationTokenSource();
            var progress = new Progress<int>(value => Console.WriteLine($"Progress: {value}%"));

            try
            {
                fileProcessor.SearchInDrive(searchPath, bannedWords, cts.Token, progress, filePath =>
                {
                   
                    Console.WriteLine($"Найден файл: {filePath}");
                }, new ManualResetEvent(true)).GetAwaiter().GetResult();

                Console.WriteLine("Поиск завершён.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
        }
    }
}
   