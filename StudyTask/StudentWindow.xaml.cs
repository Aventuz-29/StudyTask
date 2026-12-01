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
            TitleTextBlock.Text = "Задачи студента: " + _student.FullName;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadTasks();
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
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(TasksGrid.SelectedItem is TaskCompletion completion))
            {
                MessageBox.Show("Выберите задачу в таблице.",
                                "Сдача работы",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                return;
            }

            if (!completion.CurrentState.CanSubmit)
            {
                MessageBox.Show("Эту работу сдать нельзя: статус \"" + completion.StatusText + "\".",
                                "Сдача работы",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                return;
            }

            SubmitTaskWindow window = new SubmitTaskWindow(completion)
            {
                Owner = this
            };

            if (window.ShowDialog() == true)
                LoadTasks();
        }
    }
}