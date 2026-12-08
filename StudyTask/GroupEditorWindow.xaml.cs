using System;
using System.Linq;
using System.Windows;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class GroupEditorWindow : Window
    {
        public GroupEditorWindow()
        {
            InitializeComponent();
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string name = NameTextBox.Text.Trim();
            string specialty = SpecialtyTextBox.Text.Trim();
            string courseText = CourseTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Введите название группы.",
                                "Группа", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(courseText, out int course) || course < 1 || course > 6)
            {
                MessageBox.Show("Курс должен быть числом от 1 до 6.",
                                "Группа", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    if (context.Groups.Any(g => g.Name == name))
                    {
                        MessageBox.Show("Группа с таким названием уже есть.",
                                        "Группа", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    context.Groups.Add(new Group
                    {
                        Name = name,
                        Specialty = specialty,
                        Course = course
                    });

                    context.SaveChanges();
                }

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось создать группу:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}