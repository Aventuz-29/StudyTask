using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class TaskEditorWindow : Window
    {
        private readonly AppDbContext _context = new AppDbContext();
        private readonly Curator _curator;

        public bool TaskCreated { get; private set; }

        public TaskEditorWindow(Curator curator)
        {
            InitializeComponent();
            _curator = curator;
            LoadTaskTypes();
            LoadGroups();
        }

        private void LoadTaskTypes()
        {
            List<TaskType> types = Enum.GetValues(typeof(TaskType))
                                       .Cast<TaskType>()
                                       .ToList();

            TaskTypeComboBox.ItemsSource = types;
            TaskTypeComboBox.SelectedIndex = 0;
        }

        private void LoadGroups()
        {
            var groups = _context.Groups
                                 .Include(g => g.Students)
                                 .Where(g => g.CuratorId == _curator.Id)
                                 .OrderBy(g => g.Name)
                                 .ToList();

            GroupComboBox.ItemsSource = groups;
            GroupComboBox.DisplayMemberPath = nameof(Group.Name);

            if (groups.Count > 0)
                GroupComboBox.SelectedIndex = 0;

            LoadStudents();
            UpdateStudentControls();
        }

        private void LoadStudents()
        {
            if (!(GroupComboBox.SelectedItem is Group group))
            {
                StudentComboBox.ItemsSource = null;
                return;
            }

            List<Student> students = group.Students
                                          .OrderBy(s => s.FullName)
                                          .ToList();

            StudentComboBox.ItemsSource = students;

            if (students.Count > 0)
                StudentComboBox.SelectedIndex = 0;
        }

        private void UpdateStudentControls()
        {
            bool isPersonal = PersonalCheckBox.IsChecked == true;
            bool hasStudents = StudentComboBox.Items.Count > 0;

            StudentComboBox.IsEnabled = isPersonal && hasStudents;
            StudentLabel.Opacity = isPersonal ? 1.0 : 0.5;
        }

        private void GroupComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadStudents();
            UpdateStudentControls();
        }

        private void PersonalCheckBox_Click(object sender, RoutedEventArgs e)
        {
            UpdateStudentControls();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string title = TitleTextBox.Text.Trim();
            string description = DescriptionTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Введите название задачи.", "Задача",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(description))
            {
                MessageBox.Show("Введите описание задачи.", "Задача",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (DeadlinePicker.SelectedDate == null)
            {
                MessageBox.Show("Выберите дедлайн.", "Задача",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(TaskTypeComboBox.SelectedItem is TaskType taskType))
            {
                MessageBox.Show("Выберите тип задачи.", "Задача",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(GroupComboBox.SelectedItem is Group group))
            {
                MessageBox.Show("Выберите группу.", "Задача",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Student targetStudent = null;

            if (PersonalCheckBox.IsChecked == true)
            {
                if (!(StudentComboBox.SelectedItem is Student selectedStudent))
                {
                    MessageBox.Show("Выберите студента для персональной задачи.", "Задача",
                                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                targetStudent = selectedStudent;
            }

            DateTime deadline = DeadlinePicker.SelectedDate.Value.Date
                .AddHours(23)
                .AddMinutes(59);

            bool publishNow = PublishCheckBox.IsChecked == true;

            int recipientsCount = targetStudent != null ? 1 : group.Students.Count;

            if (publishNow && recipientsCount == 0)
            {
                MessageBox.Show("Получателей нет — задача будет сохранена как черновик.",
                                "Задача", MessageBoxButton.OK, MessageBoxImage.Information);
                publishNow = false;
            }

            try
            {
                Curator trackedCurator = _context.Users
                    .OfType<Curator>()
                    .First(u => u.Id == _curator.Id);

                Models.TaskFactory factory = new Models.TaskFactory();
                TaskEntity task = factory.CreateTask(
                    title,
                    description,
                    taskType,
                    deadline,
                    trackedCurator,
                    group,
                    targetStudent);

                _context.Tasks.Add(task);

                if (publishNow)
                {
                    task.Publish();


                    List<TaskCompletion> completions =
                        factory.CreateCompletionsForGroup(task, group);

                    _context.TaskCompletions.AddRange(completions);
                }

                _context.SaveChanges();

                TaskCreated = true;

                string message = publishNow
                    ? (targetStudent != null
                        ? "Задача выдана студенту " + targetStudent.FullName + "."
                        : "Задача опубликована для группы.")
                    : "Задача сохранена как черновик.";

                MessageBox.Show(message, "Задача",
                                MessageBoxButton.OK, MessageBoxImage.Information);

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить задачу:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            _context.Dispose();
            base.OnClosed(e);
        }
    }
}