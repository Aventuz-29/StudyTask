using NUnit.Framework;
using StudyTask.Models;
using StudyTask.Models.States;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Windows;
using TaskFactory = StudyTask.Models.TaskFactory;   

namespace StudyTask.Tests
{
    [TestFixture]
    public class UnitTest1
    {
        // Окна 

        [Test]
        [Apartment(ApartmentState.STA)]   
        public void AllWindows_CanBeCreated()
        {
            var curator = new Curator { Id = 1, Login = "curator", FullName = "Иванов Иван", RoleId = 1 };
            var student = new Student { Id = 2, Login = "student1", FullName = "Петров Пётр", RoleId = 2 };

            Window main = new MainWindow();
            Window curatorWindow = new CuratorWindow(curator);
            Window studentWindow = new StudentWindow(student);
            Window adminWindow = new AdminWindow();

            Assert.That(main, Is.Not.Null);
            Assert.That(curatorWindow.Title, Does.Contain("Иванов Иван"));
            Assert.That(studentWindow.Title, Does.Contain("Петров Пётр"));
            Assert.That(adminWindow.Title, Is.EqualTo("Кабинет администратора"));
        }

        // State: фабрика состояний 

        [Test]
        public void CompletionStateFactory_ReturnsCorrectStateForStatus()
        {
            var expected = new Dictionary<WorkStatus, Type>
            {
                [WorkStatus.Active] = typeof(ActiveState),
                [WorkStatus.Submitted] = typeof(SubmittedState),
                [WorkStatus.Accepted] = typeof(AcceptedState),
                [WorkStatus.ReturnedForRevision] = typeof(ReturnedState),
                [WorkStatus.Overdue] = typeof(OverdueState)
            };

            foreach (var pair in expected)
            {
                ICompletionState state = CompletionStateFactory.Create(pair.Key);

                Assert.That(state.GetType(), Is.EqualTo(pair.Value));
                Assert.That(state.Status, Is.EqualTo(pair.Key));
            }
        }

        // State: разрешённый переход 

        [Test]
        public void Submit_FromActive_MovesToSubmitted()
        {
            var completion = new TaskCompletion { Status = WorkStatus.Active };
            DateTime now = new DateTime(2026, 1, 10, 12, 0, 0);

            completion.Submit("Работа готова", "https://example.com/report.pdf", now);

            Assert.That(completion.Status, Is.EqualTo(WorkStatus.Submitted));
            Assert.That(completion.StudentComment, Is.EqualTo("Работа готова"));
            Assert.That(completion.SubmittedAt.HasValue, Is.True);
            Assert.That(completion.SubmittedAt.Value, Is.EqualTo(now));
            Assert.That(completion.CurrentState, Is.TypeOf<SubmittedState>());
        }

        // State: запрещённый переход 

        [Test]
        public void Submit_FromAccepted_Throws()
        {
            var completion = new TaskCompletion { Status = WorkStatus.Accepted };

            var ex = Assert.Throws<InvalidOperationException>(
                () => completion.Submit("Ещё раз", null, DateTime.Now));

            Assert.That(ex.Message, Does.Contain("not allowed"));
            Assert.That(completion.Status, Is.EqualTo(WorkStatus.Accepted));
        }

        // State: просрочка 

        [Test]
        public void RefreshOverdue_PastDeadline_BecomesOverdue()
        {
            DateTime now = new DateTime(2026, 1, 10, 12, 0, 0);

            var active = new TaskCompletion
            {
                Status = WorkStatus.Active,
                Task = new TaskEntity { Deadline = now.AddDays(-1) }
            };

            var returned = new TaskCompletion
            {
                Status = WorkStatus.ReturnedForRevision,
                Task = new TaskEntity { Deadline = now.AddDays(-2) }
            };

            active.RefreshOverdue(now);
            returned.RefreshOverdue(now);

            Assert.That(active.Status, Is.EqualTo(WorkStatus.Overdue));
            Assert.That(returned.Status, Is.EqualTo(WorkStatus.Overdue));
        }

        // Factory: UserFactory 

        [Test]
        public void UserFactory_CreatesCorrectTypeForRole()
        {
            var factory = new UserFactory();

            User curator = factory.Create(new Role { Id = 1, Name = nameof(Curator) },
                                          "curator", "HASH", "Иванов Иван");

            User student = factory.Create(new Role { Id = 2, Name = nameof(Student) },
                                          "student1", "HASH", "Петров Пётр", groupId: 5);

            User admin = factory.Create(new Role { Id = 3, Name = nameof(Administrator) },
                                        "admin", "HASH", "Администратор");

            Assert.That(curator, Is.TypeOf<Curator>());
            Assert.That(student, Is.TypeOf<Student>());
            Assert.That(admin, Is.TypeOf<Administrator>());

            Assert.That(student.RoleId, Is.EqualTo(2));
            Assert.That(((Student)student).GroupId, Is.EqualTo((int?)5));
        }

        // Factory: неизвестная роль 

        [Test]
        public void UserFactory_UnknownRole_Throws()
        {
            var factory = new UserFactory();
            var role = new Role { Id = 99, Name = "Manager" };

            Assert.Throws<ArgumentException>(
                () => factory.Create(role, "x", "HASH", "Кто-то"));
        }

        // Factory: TaskFactory 

        [Test]
        public void TaskFactory_CreatesActiveCompletionsForStudents()
        {
            var task = new TaskEntity { Title = "Лабораторная №1" };
            var students = new List<Student>
            {
                new Student { Id = 1, FullName = "Петров" },
                new Student { Id = 2, FullName = "Сидоров" }
            };
            var factory = new TaskFactory();

            List<TaskCompletion> completions = factory.CreateCompletions(task, students);

            Assert.That(completions, Has.Count.EqualTo(2));

            foreach (TaskCompletion completion in completions)
            {
                Assert.That(completion.Status, Is.EqualTo(WorkStatus.Active));
                Assert.That(completion.CurrentState, Is.TypeOf<ActiveState>());
            }
        }
    }
}