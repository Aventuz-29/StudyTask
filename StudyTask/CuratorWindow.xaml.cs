using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class CuratorWindow : Window
    {
        private readonly Curator _curator;

        public CuratorWindow(Curator curator)
        {
            InitializeComponent();
            _curator = curator;
            TitleTextBlock.Text = "Задачи куратора: " + _curator.FullName;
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
                    List<TaskEntity> tasks = context.Tasks
                        .Include(t => t.TargetGroup)
                        .Where(t => t.CuratorId == _curator.Id)
                        .OrderBy(t => t.Deadline)
                        .ToList();

                    TasksGrid.ItemsSource = tasks;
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

        private void CreateTaskButton_Click(object sender, RoutedEventArgs e)
        {
            TaskEditorWindow editor = new TaskEditorWindow(_curator)
            {
                Owner = this
            };

            editor.ShowDialog();

            if (editor.TaskCreated)
                LoadTasks();
        }

        private void PublishButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(TasksGrid.SelectedItem is TaskEntity selectedTask))
            {
                MessageBox.Show("Выберите задачу в таблице.",
                                "Публикация",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                return;
            }

            if (selectedTask.IsPublished)
            {
                MessageBox.Show("Задача уже опубликована.",
                                "Публикация",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    TaskEntity task = context.Tasks
                        .Include(t => t.TargetGroup)
                            .ThenInclude(g => g.Students)
                        .Include(t => t.Completions)
                        .First(t => t.Id == selectedTask.Id);

                    if (task.TargetGroup.Students.Count == 0)
                    {
                        MessageBox.Show("В группе нет студентов — публиковать некому.",
                                        "Публикация",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Warning);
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
                                    "Публикация",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Information);
                }

                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось опубликовать задачу:\n" + ex.Message,
                                "Ошибка",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
        }
    }
}