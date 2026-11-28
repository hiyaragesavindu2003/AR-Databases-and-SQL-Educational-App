using System;
using System.Collections.Generic;

namespace ARSQLExplorer.Normalization
{
    // Classes rather than C# record syntax keep the models compatible with Unity's compiler.
    public sealed class EnrollmentRecord
    {
        public int StudentId { get; }
        public string StudentName { get; }
        public string CourseId { get; }
        public string CourseTitle { get; }
        public string InstructorId { get; }
        public string InstructorName { get; }
        public int Score { get; }

        public EnrollmentRecord(int studentId, string studentName, string courseId,
            string courseTitle, string instructorId, string instructorName, int score)
        {
            StudentId = studentId;
            StudentName = studentName;
            CourseId = courseId;
            CourseTitle = courseTitle;
            InstructorId = instructorId;
            InstructorName = instructorName;
            Score = score;
        }
    }

    public sealed class NormalizedStudent
    {
        public int Id { get; }
        public string Name { get; }
        public NormalizedStudent(int id, string name) { Id = id; Name = name; }
    }

    public sealed class NormalizedCourse
    {
        public string Id { get; }
        public string Title { get; }
        public string InstructorId { get; }
        public NormalizedCourse(string id, string title, string instructorId)
        { Id = id; Title = title; InstructorId = instructorId; }
    }

    public sealed class NormalizedInstructor
    {
        public string Id { get; }
        public string Name { get; }
        public NormalizedInstructor(string id, string name) { Id = id; Name = name; }
    }

    public sealed class EnrollmentLink
    {
        public int StudentId { get; }
        public string CourseId { get; }
        public int Score { get; }
        public EnrollmentLink(int studentId, string courseId, int score)
        { StudentId = studentId; CourseId = courseId; Score = score; }
    }

    public sealed class NormalizationResult
    {
        public IReadOnlyList<NormalizedStudent> Students { get; }
        public IReadOnlyList<NormalizedCourse> Courses { get; }
        public IReadOnlyList<NormalizedInstructor> Instructors { get; }
        public IReadOnlyList<EnrollmentLink> Enrollments { get; }

        internal NormalizationResult(List<NormalizedStudent> students, List<NormalizedCourse> courses,
            List<NormalizedInstructor> instructors, List<EnrollmentLink> enrollments)
        {
            Students = students.AsReadOnly();
            Courses = courses.AsReadOnly();
            Instructors = instructors.AsReadOnly();
            Enrollments = enrollments.AsReadOnly();
        }
    }

    public static class NormalizationDemoData
    {
        public static IReadOnlyList<EnrollmentRecord> Enrollments { get; } = Array.AsReadOnly(new[]
        {
            new EnrollmentRecord(101, "Amal", "C10", "SQL", "I1", "Perera", 85),
            new EnrollmentRecord(101, "Amal", "C20", "Databases", "I1", "Perera", 78),
            new EnrollmentRecord(102, "Nimal", "C10", "SQL", "I1", "Perera", 72),
            new EnrollmentRecord(103, "Kamal", "C30", "Networks", "I2", "Silva", 90)
        });
    }
}
