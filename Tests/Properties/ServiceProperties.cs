using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Online_Course_Enrollment_System_Properties.Domain;
using Online_Course_Enrollment_System_Properties.Tests.Arbitraries;

namespace Online_Course_Enrollment_System_Properties.Tests.Properties
{
    public class ServiceProperties
    {
        // P5 · Оракул
        // Запис через EnrollmentService (завантажити → записати → зберегти) дає той самий
        // результат, що й прямий виклик Course.Enroll. Сервіс і оракул працюють
        // з різними, незалежними об'єктами курсу.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Service_enroll_matches_direct_course_enroll(Course template, Student[] students)
        {
            var service = new EnrollmentService(new EnrollmentRepository());
            service.CreateCourse(template.Id, template.Capacity);

            var oracle = new Course(template.Id, template.Capacity);

            foreach (var s in students)
                service.Enroll(template.Id, s).Should().Be(oracle.Enroll(s));

            foreach (var s in students)
                service.CoursesOf(s.Id).Should().Be(oracle.IsEnrolled(s.Id) ? 1 : 0);

            service.TotalEnrollments().Should().Be(oracle.Students.Count);
        }

        // Виняток · EnrollmentService.CreateCourse
        // Повторне створення курсу з тим самим Id кидає InvalidOperationException.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public void Creating_existing_course_throws(Course template)
        {
            var service = new EnrollmentService(new EnrollmentRepository());
            service.CreateCourse(template.Id, template.Capacity);

            Action act = () => service.CreateCourse(template.Id, template.Capacity);

            act.Should().Throw<InvalidOperationException>();
        }

        // Виняток · EnrollmentService.Enroll (+ передумова When)
        // Запис на курс, якого немає в репозиторії, кидає KeyNotFoundException.
        [Property(Arbitrary = new[] { typeof(CourseArbitraries) })]
        public Property Enroll_into_missing_course_throws_when(Course existing, Course requested, Student student)
        {
            var service = new EnrollmentService(new EnrollmentRepository());
            service.CreateCourse(existing.Id, existing.Capacity);

            bool applicable = requested.Id != existing.Id;
            bool ok = true;

            if (applicable)
            {
                Action act = () => service.Enroll(requested.Id, student);
                act.Should().Throw<KeyNotFoundException>();
            }

            return ok.When(applicable);
        }
    }
}
