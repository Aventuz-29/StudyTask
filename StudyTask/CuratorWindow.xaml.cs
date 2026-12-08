using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class CuratorWindow : Window
    {
        private readonly Curator _curator;
        private bool _initialized;

        private class GroupFilterItem
        {
            public int? GroupId { get; set; }
            public string Title { get; set; } = string.Empty;
        }

        public CuratorWindow(Curator curator)
        {
            InitializeComponent();
            _curator = curator;

            Title = "Кабинет куратора — " + _curator.FullName;
            TitleTextBlock.Text = "Задачи куратора: " + _curator.FullName;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshOverdueTasks();

            LoadGroupFilter();
            _initialized = true;

            LoadTasks();
            LoadPending();
        }

        private void AboutMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AboutWindow about = new AboutWindow
            {
                Owner = this
            };

            about.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow login = new MainWindow();
            login.Show();
            Close();
        }

        private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!ReferenceEquals(e.Source, MainTabs))
                return;

            if (ReviewTab != null && ReviewTab.IsSelected)
                LoadPending();
        }

        private void ReloadAll()
        {
            LoadTasks();
            LoadPending();
        }

        private void RefreshOverdueTasks()
        {
            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    DateTime now = DateTime.Now;

                    List<TaskCompletion> items = context.TaskCompletions
                        .Include(c => c.Task)
                        .Where(c => c.Task.CuratorId == _curator.Id
                                    && (c.Status == WorkStatus.Active
                                        || c.Status == WorkStatus.ReturnedForRevision))
                        .ToList();

                    int changed = 0;

                    foreach (TaskCompletion completion in items)
                    {
                        if (completion.Task == null || completion.Task.Deadline >= now)
                            continue;

                        WorkStatus before = completion.Status;

                        completion.RefreshOverdue(now);

                        if (completion.Status != before)
                            changed++;
                    }

                    if (changed > 0)
                        context.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось обновить просроченные работы:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadGroupFilter()
        {
            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    List<Group> groups = context.Groups
                        .Where(g => g.CuratorId == _curator.Id)
                        .OrderBy(g => g.Name)
                        .ToList();

                    List<GroupFilterItem> items = new List<GroupFilterItem>
                    {
                        new GroupFilterItem { GroupId = null, Title = "Все группы" }
                    };

                    items.AddRange(groups.Select(g => new GroupFilterItem
                    {
                        GroupId = g.Id,
                        Title = g.Name
                    }));

                    GroupFilterComboBox.ItemsSource = items;
                    GroupFilterComboBox.SelectedIndex = 0;

                    ReportGroupComboBox.ItemsSource = groups;
                    ReportGroupComboBox.SelectedIndex = groups.Count > 0 ? 0 : -1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить список групп:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_initialized)
                return;

            LoadTasks();
        }

        private void LoadTasks()
        {
            try
            {
                GroupFilterItem filter = GroupFilterComboBox.SelectedItem as GroupFilterItem;
                int statusIndex = StatusFilterComboBox.SelectedIndex;

                using (AppDbContext context = new AppDbContext())
                {
                    var query = context.Tasks
                        .Include(t => t.TargetGroup)
                        .Include(t => t.TargetStudent)
                        .Where(t => t.CuratorId == _curator.Id);

                    if (filter != null && filter.GroupId.HasValue)
                        query = query.Where(t => t.GroupId == filter.GroupId.Value);

                    if (statusIndex == 1)
                        query = query.Where(t => !t.IsPublished);
                    else if (statusIndex == 2)
                        query = query.Where(t => t.IsPublished);

                    TasksGrid.ItemsSource = query
                        .OrderBy(t => t.Deadline)
                        .ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить задачи:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateTaskButton_Click(object sender, RoutedEventArgs e)
        {
            TaskEditorWindow editor = new TaskEditorWindow(_curator) { Owner = this };

            editor.ShowDialog();

            if (editor.TaskCreated)
                ReloadAll();
        }

        private void PublishButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(TasksGrid.SelectedItem is TaskEntity selectedTask))
            {
                MessageBox.Show("Выберите задачу в таблице.",
                                "Публикация", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedTask.IsPublished)
            {
                MessageBox.Show("Задача уже опубликована.",
                                "Публикация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    TaskEntity task = context.Tasks
                        .Include(t => t.TargetGroup).ThenInclude(g => g.Students)
                        .Include(t => t.TargetStudent)
                        .Include(t => t.Completions)
                        .First(t => t.Id == selectedTask.Id);

                    int recipients = task.TargetStudent != null
                        ? 1
                        : task.TargetGroup.Students.Count;

                    if (recipients == 0)
                    {
                        MessageBox.Show("В группе нет студентов — публиковать некому.",
                                        "Публикация", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    task.Publish();

                    Models.TaskFactory factory = new Models.TaskFactory();
                    List<TaskCompletion> completions =
                        factory.CreateCompletionsForGroup(task, task.TargetGroup);

                    HashSet<int> existing = context.TaskCompletions
                        .Where(c => c.TaskId == task.Id)
                        .Select(c => c.StudentId)
                        .ToHashSet();

                    List<TaskCompletion> toAdd = completions
                        .Where(c => !existing.Contains(c.StudentId))
                        .ToList();

                    context.TaskCompletions.AddRange(toAdd);
                    context.SaveChanges();

                    MessageBox.Show("Задача опубликована. Создано выполнений: " + toAdd.Count,
                                    "Публикация", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                ReloadAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось опубликовать задачу:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadPending()
        {
            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    List<TaskCompletion> items = context.TaskCompletions
                        .Include(c => c.Task)
                        .Include(c => c.Student)
                        .Where(c => c.Status == WorkStatus.Submitted
                                    && c.Task.CuratorId == _curator.Id)
                        .OrderBy(c => c.SubmittedAt)
                        .ToList();

                    PendingGrid.ItemsSource = items;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить работы на проверке:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PendingGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool hasSelection = PendingGrid.SelectedItem is TaskCompletion;

            AcceptButton.IsEnabled = hasSelection;
            ReturnButton.IsEnabled = hasSelection;
        }

        private void AcceptButton_Click(object sender, RoutedEventArgs e)
        {
            TaskCompletion selected = PendingGrid.SelectedItem as TaskCompletion;

            if (selected == null)
            {
                MessageBox.Show("Выберите работу в таблице.",
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string taskTitle = selected.Task != null
                ? selected.Task.Title
                : "Задача №" + selected.TaskId;

            ReviewWindow dialog = new ReviewWindow(taskTitle, needGrade: true)
            {
                Owner = this
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    TaskCompletion completion = context.TaskCompletions
                        .Include(c => c.Task)
                        .First(c => c.Id == selected.Id);

                    completion.Accept(dialog.Grade, dialog.Comment, DateTime.Now);

                    context.SaveChanges();
                }

                MessageBox.Show("Работа принята.",
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message,
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить результат:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ReloadAll();
        }

        private void ReturnButton_Click(object sender, RoutedEventArgs e)
        {
            TaskCompletion selected = PendingGrid.SelectedItem as TaskCompletion;

            if (selected == null)
            {
                MessageBox.Show("Выберите работу в таблице.",
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string taskTitle = selected.Task != null
                ? selected.Task.Title
                : "Задача №" + selected.TaskId;

            ReviewWindow dialog = new ReviewWindow(taskTitle, needGrade: false)
            {
                Owner = this
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    TaskCompletion completion = context.TaskCompletions
                        .Include(c => c.Task)
                        .First(c => c.Id == selected.Id);

                    completion.ReturnForRevision(dialog.Comment, DateTime.Now);

                    context.SaveChanges();
                }

                MessageBox.Show("Работа возвращена на доработку.",
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message,
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось вернуть работу:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            ReloadAll();
        }

        private void PendingGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!(PendingGrid.SelectedItem is TaskCompletion completion))
                return;

            if (string.IsNullOrWhiteSpace(completion.FileLink))
            {
                MessageBox.Show("У этой работы нет ссылки на файл.",
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(completion.FileLink)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось открыть ссылку:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BuildReportButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(ReportGroupComboBox.SelectedItem is Group group))
            {
                MessageBox.Show("Выберите группу.",
                                "Отчёт", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    var rows = context.Students
                        .Where(s => s.GroupId == group.Id)
                        .OrderBy(s => s.FullName)
                        .Select(s => new
                        {
                            s.FullName,
                            Total = context.TaskCompletions
                                .Count(c => c.StudentId == s.Id && c.Task.GroupId == group.Id),
                            Accepted = context.TaskCompletions
                                .Count(c => c.StudentId == s.Id
                                            && c.Task.GroupId == group.Id
                                            && c.Status == WorkStatus.Accepted),
                            Average = context.TaskCompletions
                                .Where(c => c.StudentId == s.Id
                                            && c.Task.GroupId == group.Id
                                            && c.Status == WorkStatus.Accepted
                                            && c.Grade != null)
                                .Select(c => (double?)c.Grade)
                                .Average()
                        })
                        .ToList();

                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("ОТЧЁТ ПО ГРУППЕ");
                    sb.AppendLine("Группа:      " + group.Name);
                    sb.AppendLine("Специальность: " + group.Specialty);
                    sb.AppendLine("Курс:        " + group.Course);
                    sb.AppendLine("Сформирован: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                    sb.AppendLine(new string('-', 78));

                    if (rows.Count == 0)
                    {
                        sb.AppendLine("В группе нет студентов.");
                    }
                    else
                    {
                        foreach (var row in rows)
                        {
                            string avg = row.Average.HasValue
                                ? row.Average.Value.ToString("0.00")
                                : "—";

                            sb.AppendLine(
                                "Студент " + row.FullName +
                                " сдал " + row.Accepted + " из " + row.Total +
                                " задач. Средний балл: " + avg);
                        }

                        sb.AppendLine(new string('-', 78));

                        int totalTasks = rows.Sum(r => r.Total);
                        int totalAccepted = rows.Sum(r => r.Accepted);
                        int withGrade = rows.Count(r => r.Average.HasValue);
                        double? groupAverage = withGrade > 0
                            ? rows.Where(r => r.Average.HasValue).Average(r => r.Average!.Value)
                            : (double?)null;

                        sb.AppendLine("Всего студентов: " + rows.Count);
                        sb.AppendLine("Всего выполнений: " + totalTasks);
                        sb.AppendLine("Принято: " + totalAccepted);
                        sb.AppendLine("Средний балл по группе: " +
                                      (groupAverage.HasValue
                                          ? groupAverage.Value.ToString("0.00")
                                          : "—"));
                    }

                    ReportTextBox.Text = sb.ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сформировать отчёт:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}