using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace To_Do_List_Widget
{
    // Represents a single to-do item — stores the task text and whether its checkbox is checked
    public class TaskItem : INotifyPropertyChanged
    {
        private string _text = string.Empty;
        private bool _isChecked;
        private bool _isCompleted;

        public string Text
        {
            get => _text;
            set { _text = value; OnPropertyChanged(nameof(Text)); }
        }

        // When IsChecked changes, the UI automatically shows/hides the delete button
        public bool IsChecked
        {
            get => _isChecked;
            set { _isChecked = value; OnPropertyChanged(nameof(IsChecked)); }
        }

        // This controls the true completed metric the user meant (clicking the green checkmark)
        public bool IsCompleted
        {
            get => _isCompleted;
            set { _isCompleted = value; OnPropertyChanged(nameof(IsCompleted)); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        // ObservableCollection automatically tells the ListBox to refresh whenever a task is added or removed
        private readonly ObservableCollection<TaskItem> _tasks = new ObservableCollection<TaskItem>();
        public MainWindow()
        {
            InitializeComponent();
            // Connect our task collection to the ListBox so it displays our TaskItem objects
            TasksList.ItemsSource = _tasks;
            _tasks.CollectionChanged += Tasks_CollectionChanged;
            UpdateTaskCounter();
        }

        private void Tasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (TaskItem item in e.NewItems.OfType<TaskItem>())
                {
                    item.PropertyChanged += TaskItem_PropertyChanged;
                }
            }
            if (e.OldItems != null)
            {
                foreach (TaskItem item in e.OldItems.OfType<TaskItem>())
                {
                    item.PropertyChanged -= TaskItem_PropertyChanged;
                }
            }
            UpdateTaskCounter();
        }

        private void TaskItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            // Now checking IsCompleted instead, since the blue box shouldn't trigger the count
            if (e.PropertyName == nameof(TaskItem.IsCompleted) || e.PropertyName == nameof(TaskItem.IsChecked))
            {
                UpdateTaskCounter();
            }
        }

        private void UpdateTaskCounter()
        {
            int total = _tasks.Count;
            // Count based on the green checkmark (IsCompleted), not the blue toggle box
            int completed = _tasks.Count(t => t.IsCompleted);
            TaskCounterText.Text = $"{completed} / {total}";

            // If tasks aren't empty and all are complete, trigger the reset.
            if (total > 0 && completed == total)
            {
                // Give a brief moment for the checkmark to render before clearing it out
                Dispatcher.InvokeAsync(async () =>
                {
                    await System.Threading.Tasks.Task.Delay(1000); // Wait 1 second to show checkmark
                    MessageBox.Show("All tasks completed! Saving list to history and resetting the app.", "Set Complete", MessageBoxButton.OK, MessageBoxImage.Information);
                    SaveAndResetTasks();
                }, System.Windows.Threading.DispatcherPriority.Background);
            }
        }

        private void SaveAndResetTasks()
        {
            try
            {
                string filePath = "completed_tasks_history.json";
                List<List<TaskItem>> history = new List<List<TaskItem>>();
                
                if (File.Exists(filePath))
                {
                    string json = File.ReadAllText(filePath);
                    var existing = JsonSerializer.Deserialize<List<List<TaskItem>>>(json);
                    if (existing != null) history = existing;
                }
                
                history.Add(new List<TaskItem>(_tasks));
                
                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(filePath, JsonSerializer.Serialize(history, options));
                
                _tasks.Clear();
            }
            catch
            {
                // Ensure we clear in case the file cannot be written to
                _tasks.Clear();
            }
        }

        // This allows you to click and drag the widget anywhere
        private void Window_MouseDown(object sender, MouseButtonEventArgs e)    
        {
            // This line clears the blue selection box when clicking the background
            TasksList.SelectedItem = null;

            if (e.ChangedButton == MouseButton.Left)
                this.DragMove();
        }

        // This method runs whenever the "+Task" button is clicked over in MainWindow.xaml
        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            // 1. Check if the text box has something actually typed in it (isn't empty or just spaces)
            if (!string.IsNullOrWhiteSpace(TaskInputBox.Text))
            {
                // 2. Wrap the text in a TaskItem object and add it to our collection
                _tasks.Add(new TaskItem { Text = TaskInputBox.Text });

                // 3. Empty out the text box so it's fresh and ready for the user to type their next task
                TaskInputBox.Text = string.Empty;
            }
        }

        // This runs when the delete button (✕) on a task is clicked
        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            // The button's DataContext is the TaskItem it belongs to — use it to find and remove the right task
            if (sender is Button btn && btn.DataContext is TaskItem task)
            {
                _tasks.Remove(task);
            }
        }

        // This runs when the green checkmark button (✓) is clicked
        private void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is TaskItem task)
            {
                task.IsCompleted = true;
            }
        }

        // This runs when the user presses Enter while focused on the button
        private void AddTaskButton_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddTask_Click(sender, e);
            }
        }

        // This runs when the user presses Enter while typing in the text box
        // This way they don't need to click the button at all
        private void TaskInputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddTask_Click(sender, e);
            }
        }

        private void CheckBoxButtonUI_Click()
        {

        }
    }
}