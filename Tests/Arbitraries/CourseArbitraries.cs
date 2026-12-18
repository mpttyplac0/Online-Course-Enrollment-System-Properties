using FsCheck;
using FsCheck.Fluent;
using Online_Course_Enrollment_System_Properties.Domain;

namespace Online_Course_Enrollment_System_Properties.Tests.Arbitraries
{
    // Зразки з проєкту лекції: FuelTankGen (залежні значення), VehicleGen (генератор з генератора).
    public static class CourseArbitraries
    {
        // Id студента: "S1" ... "S20". Невеликий діапазон робить збіги Id частими —
        // це корисно для правила «один студент не записується двічі».
        private static Gen<string> StudentIdGen() =>
            Gen.Choose(1, 20).Select(n => $"S{n}");

        // Id курсу: "C1" ... "C50" — завжди непорожній рядок.
        private static Gen<string> CourseIdGen() =>
            Gen.Choose(1, 50).Select(n => $"C{n}");

        // Місткість курсу: завжди >= 1.
        // Граничне значення 1 (мінімальна місткість) випадає часто, щоб курс
        // швидко заповнювався і перевірялась поведінка «курс повний».
        private static Gen<int> CapacityGen() =>
            Gen.Frequency(
                (1, Gen.Constant(1)),
                (1, Gen.Constant(2)),
                (3, Gen.Choose(1, 10)),
                (3, Gen.Choose(11, 30)));

        // Student — простий генератор об'єкта (як RouteGen у лекції).
        // Конструктор ніколи не кидає виняток, бо Id завжди непорожній.
        public static Arbitrary<Student> Student() =>
            StudentIdGen()
                .Select(id => new Student(id))
                .ToArbitrary();

        // Course — генератор, що використовує інші генератори (як VehicleGen):
        // Id береться з CourseIdGen, місткість — з CapacityGen (>= 1).
        public static Arbitrary<Course> Course() =>
            (from id in CourseIdGen()
             from capacity in CapacityGen()
             select new Course(id, capacity))
            .ToArbitrary();

        // Масив студентів (Student[]) окремо писати не потрібно:
        // FsCheck сам побудує його з генератора Student(), як Vehicle[] у тестах автопарку (FleetPropertyTests).
    }
}
