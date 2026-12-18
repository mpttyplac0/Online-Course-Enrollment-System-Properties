using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class CourseProperties
    {
        // Незалежна копія курсу (у Domain немає Copy/Clone, а змінювати Domain не можна):
        // новий курс з тими самими Id і місткістю, на який записано тих самих студентів.
        private static Course Copy(Course source)
        {
            var copy = new Course(source.Id, source.Capacity);
            foreach (var s in source.Students)
                copy.Enroll(s);
            return copy;
        }

        // Наповнює курс студентами з масиву, який згенерував FsCheck (як Vehicle[] у лекції).
        private static Course Filled(Course course, Student[] students)
        {
            foreach (var s in students)
                course.Enroll(s);
            return course;
        }

        // P2 · Інваріант
        // Після будь-якої послідовності записів кількість студентів не перевищує Capacity,
        // а вільних місць не буває менше нуля.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Students_never_exceed_capacity(Course course, Student[] students)
        {
            foreach (var s in students)
            {
                course.Enroll(s);

                course.Students.Count.Should().BeLessThanOrEqualTo(course.Capacity);
                course.FreeSeats.Should().BeGreaterThanOrEqualTo(0);
            }
        }

        // P1 · Туди й назад (+ передумова When)
        // Enroll → Unenroll повертає курс до початкового стану.
        // Правило має сенс лише тоді, коли курс не повний і студента ще немає на курсі.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Enroll_then_unenroll_restores_course_when(Course course, Student[] already, Student student)
        {
            Filled(course, already);

            bool applicable = !course.IsFull && !course.IsEnrolled(student.Id);
            bool ok = true;

            if (applicable)
            {
                var before = course.Students.ToList();
                int freeBefore = course.FreeSeats;

                bool enrolled = course.Enroll(student);
                course.Unenroll(student.Id);

                ok = enrolled
                     && course.Students.SequenceEqual(before)
                     && course.FreeSeats == freeBefore
                     && !course.IsEnrolled(student.Id);
            }

            return ok.When(applicable);
        }

        // P3 · Ідемпотентність
        // Повторний Enroll того самого студента нічого не змінює і повертає false.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Enrolling_same_student_twice_equals_once(Course course, Student[] already, Student student)
        {
            Filled(course, already);

            course.Enroll(student);
            var afterFirst = course.Students.ToList();

            bool second = course.Enroll(student);

            second.Should().BeFalse();
            course.Students.Should().Equal(afterFirst);
        }

        // P4 · Різні шляхи (+ передумова When)
        // Якщо всі різні студенти вміщаються в курс, порядок запису не важливий:
        // запис у прямому і зворотному порядку дає ту саму множину студентів.
        // Кожен шлях отримує власну копію курсу.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Enroll_order_does_not_matter_when_everyone_fits(Course course, Student[] students)
        {
            int distinct = students.Select(s => s.Id).Distinct().Count();
            bool applicable = distinct <= course.Capacity;
            bool ok = true;

            if (applicable)
            {
                var forward = Filled(Copy(course), students);
                var backward = Filled(Copy(course), students.Reverse().ToArray());

                ok = forward.Students.Select(s => s.Id).OrderBy(id => id)
                        .SequenceEqual(backward.Students.Select(s => s.Id).OrderBy(id => id))
                     && forward.Students.Count == distinct;
            }

            return ok.When(applicable);
        }

        // P7 · Легко перевірити
        // Кількість успішних (true) викликів Enroll дорівнює кількості студентів на курсі,
        // а кожен студент на курсі є у вхідному масиві і трапляється лише один раз.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Successful_enrollments_match_students_on_course(Course course, Student[] students)
        {
            int successes = students.Count(s => course.Enroll(s));

            course.Students.Should().HaveCount(successes);
            course.Students.Should().OnlyHaveUniqueItems();
            course.Students.Should().BeSubsetOf(students);
        }

        // P8 · Без винятків
        // Запис будь-якого (не null) студента на будь-який курс не кидає виняток,
        // навіть коли курс уже повний або студент уже записаний.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Enrolling_any_students_never_throws(Course course, Student[] students)
        {
            Action act = () => Filled(course, students);

            act.Should().NotThrow();
        }

        // Виняток · Unenroll (+ передумова When)
        // Скасування запису студента, якого немає на курсі, кидає InvalidOperationException.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Unenroll_of_not_enrolled_student_throws_when(Course course, Student[] already, Student student)
        {
            Filled(course, already);

            bool applicable = !course.IsEnrolled(student.Id);
            bool ok = true;

            if (applicable)
            {
                Action act = () => course.Unenroll(student.Id);
                act.Should().Throw<InvalidOperationException>();
            }

            return ok.When(applicable);
        }

        // Виняток · Enroll
        // Запис null замість студента кидає ArgumentNullException.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Enroll_null_throws(Course course)
        {
            Action act = () => course.Enroll(null!);

            act.Should().Throw<ArgumentNullException>();
        }

        // Виняток · конструктор Course
        // Курс з місткістю 0 або від'ємною створити не можна — ArgumentException.
        // NonNegativeInt дає 0, 1, 2, ...; мінус робить з нього 0, -1, -2, ... (без Math.Abs).
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Course_with_non_positive_capacity_throws(NonNegativeInt n)
        {
            int capacity = -n.Get;

            Action act = () => new Course("C1", capacity);

            act.Should().Throw<ArgumentException>();
        }
    }
}
