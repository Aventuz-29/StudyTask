using System.Windows;

namespace StudyTask
{
    public partial class ReviewWindow : Window
    {
        private readonly bool _needGrade;

        /// <summary>
        /// Оценка заполняется только в режиме «Принять»
        /// </summary>
        public int Grade { get; private set; }

        /// <summary>
        /// Комментарий куратора
        /// </summary>
        public string Comment { get; private set; }

        public ReviewWindow(string taskTitle, bool needGrade)
        {
            InitializeComponent();

            _needGrade = needGrade;
            TaskTitleTextBlock.Text = taskTitle;

            if (needGrade)
            {
                Title = "Принять работу";
                GradePanel.Visibility = Visibility.Visible;
                CommentLabel.Text = "Комментарий (необязательно)";
            }
            else
            {
                Title = "Вернуть на доработку";
                GradePanel.Visibility = Visibility.Collapsed;
                CommentLabel.Text = "Что исправить";
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (_needGrade)
            {
                if (!int.TryParse(GradeTextBox.Text.Trim(), out int grade))
                {
                    MessageBox.Show("Введите оценку числом.",
                                    "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (grade < 1 || grade > 5)
                {
                    MessageBox.Show("Оценка должна быть от 1 до 5.",
                                    "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                Grade = grade;
            }
            else if (string.IsNullOrWhiteSpace(CommentTextBox.Text))
            {
                MessageBox.Show("Напишите, что нужно исправить.",
                                "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Comment = CommentTextBox.Text.Trim();
            DialogResult = true;
        }
    }
}