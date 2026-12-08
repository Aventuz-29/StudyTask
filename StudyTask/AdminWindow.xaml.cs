using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using StudyTask.Data;
using StudyTask.Models;

namespace StudyTask
{
    public partial class AdminWindow : Window
    {
        public AdminWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadCurators();
            LoadGroups();
            LoadUsers();
        }

        private void LoadCurators()
        {
            using (AppDbContext context = new AppDbContext())
            {
                List<Curator> curators = context.Users
                    .OfType<Curator>()
                    .OrderBy(c => c.FullName)
                    .ToList();

                CuratorsComboBox.ItemsSource = curators;
                CuratorsComboBox.SelectedIndex = curators.Count > 0 ? 0 : -1;
            }
        }

        private void LoadGroups()
        {
            using (AppDbContext context = new AppDbContext())
            {
                List<Group> groups = context.Groups
                    .Include(g => g.Curator)
                    .OrderBy(g => g.Name)
                    .ToList();

                GroupsGrid.ItemsSource = groups;

                GroupsComboBox.ItemsSource = groups;
                GroupsComboBox.SelectedIndex = groups.Count > 0 ? 0 : -1;
            }
        }

        private void LoadUsers()
        {
            using (AppDbContext context = new AppDbContext())
            {
                context.Students.Include(s => s.Group).ToList();

                List<User> users = context.Users
                    .Include(u => u.Role)
                    .OrderBy(u => u.FullName)
                    .ToList();

                UsersGrid.ItemsSource = users;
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

        private void CreateGroupButton_Click(object sender, RoutedEventArgs e)
        {
            GroupEditorWindow editor = new GroupEditorWindow { Owner = this };

            if (editor.ShowDialog() == true)
            {
                LoadGroups();
                LoadUsers();
            }
        }

        private void AssignCuratorButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(GroupsGrid.SelectedItem is Group selectedGroup))
            {
                MessageBox.Show("Выберите группу в таблице.",
                                "Группы", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(CuratorsComboBox.SelectedItem is Curator selectedCurator))
            {
                MessageBox.Show("Выберите куратора в списке.",
                                "Группы", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    Group group = context.Groups.First(g => g.Id == selectedGroup.Id);
                    Curator curator = context.Users
                        .OfType<Curator>()
                        .First(c => c.Id == selectedCurator.Id);

                    group.SetCurator(curator);

                    context.SaveChanges();
                }

                MessageBox.Show("Куратор назначен на группу \"" + selectedGroup.Name + "\".",
                                "Группы", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadGroups();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось назначить куратора:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void AddToGroupButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(UsersGrid.SelectedItem is Student selectedStudent))
            {
                MessageBox.Show("Выберите студента в таблице.",
                                "Пользователи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(GroupsComboBox.SelectedItem is Group selectedGroup))
            {
                MessageBox.Show("Выберите группу.",
                                "Пользователи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    Student student = context.Students.First(s => s.Id == selectedStudent.Id);
                    Group group = context.Groups.First(g => g.Id == selectedGroup.Id);

                    group.Enroll(student);

                    context.SaveChanges();
                }

                MessageBox.Show("Студент добавлен в группу \"" + selectedGroup.Name + "\".",
                                "Пользователи", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось добавить студента в группу:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExcludeFromGroupButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(UsersGrid.SelectedItem is Student selectedStudent))
            {
                MessageBox.Show("Выберите студента в таблице.",
                                "Пользователи", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedStudent.GroupId == null)
            {
                MessageBox.Show("Студент и так не состоит в группе.",
                                "Пользователи", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                using (AppDbContext context = new AppDbContext())
                {
                    Student student = context.Students.First(s => s.Id == selectedStudent.Id);

                    student.Group = null;
                    student.GroupId = null;

                    context.SaveChanges();
                }

                MessageBox.Show("Студент исключён из группы.",
                                "Пользователи", MessageBoxButton.OK, MessageBoxImage.Information);

                LoadUsers();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось исключить студента:\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MainWindow login = new MainWindow();
            login.Show();
            Close();
        }
    }
}