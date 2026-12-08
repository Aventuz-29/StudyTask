using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class StudentWindow : Window
    {
        private readonly Student _student;

        public StudentWindow(Student student)
        {
            InitializeComponent();
            _student = student;

            Title = "Кабинет студента — " + _student.FullName;
            TitleTextBlock.Text = "Задачи студента: " + _student.FullName;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            RefreshOverdueTasks();
            LoadTasks();
        }

        /// <summary>
        /// Помечает просроченные работы
        /// </summary>
        private void RefreshOverdueTasks()
        {
            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    DateTime now = DateTime.Now;

                    List<TaskCompletion> items = context.TaskCompletions
                        .Include(c => c.Task)
                        .Where(c => c.StudentId == _student.Id
                                    && (c.Status == WorkStatus.Active
                                        || c.Status == WorkStatus.ReturnedForRevision))
                        .ToList();

                    int changed = 0;

                    foreach (TaskCompletion completion in items)
                    {
                        if (completion.Task == null)
                            continue;

                        if (completion.Task.Deadline >= now)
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

        private void LoadTasks()
        {
            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    List<TaskCompletion> items = context.TaskCompletions
                        .Include(c => c.Task)
                        .Where(c => c.StudentId == _student.Id)
                        .OrderBy(c => c.Task.Deadline)
                        .ToList();

                    TasksGrid.ItemsSource = items;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить задачи:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AboutMenuItem_Click(object sender, RoutedEventArgs e)
        {
            AboutWindow about = new AboutWindow
            {
                Owner = this
            };

            about.ShowDialog();
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(TasksGrid.SelectedItem is TaskCompletion completion))
            {
                MessageBox.Show("Выберите задачу в таблице.",
                                "Сдача работы", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!completion.CurrentState.CanSubmit)
            {
                MessageBox.Show("Эту работу сдать нельзя: статус \"" + completion.StatusText + "\".",
                                "Сдача работы", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SubmitTaskWindow window = new SubmitTaskWindow(completion)
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
                LoadTasks();
        }
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow login = new MainWindow();
            login.Show();
            Close();
        }
    }
}