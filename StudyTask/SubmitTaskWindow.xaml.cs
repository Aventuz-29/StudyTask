using System;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class SubmitTaskWindow : Window
    {
        private readonly int _completionId;

        public SubmitTaskWindow(TaskCompletion completion)
        {
            InitializeComponent();

            _completionId = completion.Id;

            TaskTitleTextBlock.Text = completion.Task != null
                ? completion.Task.Title
                : "Задача №" + completion.TaskId;

            CommentTextBox.Text = completion.StudentComment;
            FileLinkTextBox.Text = completion.FileLink;
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            string comment = CommentTextBox.Text.Trim();
            string fileLink = FileLinkTextBox.Text.Trim();

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    TaskCompletion completion = context.TaskCompletions
                        .Include(c => c.Task)
                        .First(c => c.Id == _completionId);

                    completion.Submit(comment, fileLink, DateTime.Now);

                    context.SaveChanges();
                }

                MessageBox.Show("Работа отправлена на проверку.",
                                "Сдача работы",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message,
                                "Сдача работы",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
            }
        }
    }
}