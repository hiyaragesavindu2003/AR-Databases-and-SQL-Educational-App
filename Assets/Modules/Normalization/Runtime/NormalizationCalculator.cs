using System;
using System.Collections.Generic;

namespace ARSQLExplorer.Normalization
{
    public static class NormalizationCalculator
    {
        // A teaching example, not a general normal-form inference engine. Assumptions:
        // one instructor per course; one enrolment per (Student_ID, Course_ID).
        // Student_ID -> Name; Course_ID -> Title, Instructor_ID;
        // Instructor_ID -> Instructor_Name; (Student_ID, Course_ID) -> Score.
        public static NormalizationResult Decompose(IReadOnlyList<EnrollmentRecord> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            var students = new List<NormalizedStudent>();
            var courses = new List<NormalizedCourse>();
            var instructors = new List<NormalizedInstructor>();
            var enrollments = new List<EnrollmentLink>();
            var studentById = new Dictionary<int, NormalizedStudent>();
            var courseById = new Dictionary<string, NormalizedCourse>(StringComparer.Ordinal);
            var instructorById = new Dictionary<string, NormalizedInstructor>(StringComparer.Ordinal);
            var keys = new HashSet<(int, string)>();

            foreach (var row in source)
            {
                if (row == null) throw new ArgumentException("An enrolment row is null.", nameof(source));
                RequireText(row.StudentName, source);
                RequireText(row.CourseId, source);
                RequireText(row.CourseTitle, source);
                RequireText(row.InstructorId, source);
                RequireText(row.InstructorName, source);
                if (!keys.Add((row.StudentId, row.CourseId)))
                    throw new ArgumentException("Duplicate composite enrolment key.", nameof(source));

                if (studentById.TryGetValue(row.StudentId, out var student))
                {
                    if (student.Name != row.StudentName)
                        throw new ArgumentException("Student_ID determines a single Name.", nameof(source));
                }
                else
                {
                    student = new NormalizedStudent(row.StudentId, row.StudentName);
                    studentById.Add(row.StudentId, student);
                    students.Add(student);
                }
                if (courseById.TryGetValue(row.CourseId, out var course))
                {
                    if (course.Title != row.CourseTitle || course.InstructorId != row.InstructorId)
                        throw new ArgumentException("Course_ID determines Title and Instructor_ID.", nameof(source));
                }
                else
                {
                    course = new NormalizedCourse(row.CourseId, row.CourseTitle, row.InstructorId);
                    courseById.Add(row.CourseId, course);
                    courses.Add(course);
                }
                if (instructorById.TryGetValue(row.InstructorId, out var instructor))
                {
                    if (instructor.Name != row.InstructorName)
                        throw new ArgumentException("Instructor_ID determines a single Instructor_Name.", nameof(source));
                }
                else
                {
                    instructor = new NormalizedInstructor(row.InstructorId, row.InstructorName);
                    instructorById.Add(row.InstructorId, instructor);
                    instructors.Add(instructor);
                }
                enrollments.Add(new EnrollmentLink(row.StudentId, row.CourseId, row.Score));
            }
            // Lists retain first-seen input order; dictionary iteration never controls display order.
            return new NormalizationResult(students, courses, instructors, enrollments);
        }

        public static IReadOnlyList<EnrollmentRecord> Reconstruct(NormalizationResult tables)
        {
            if (tables == null) throw new ArgumentNullException(nameof(tables));
            var students = new Dictionary<int, NormalizedStudent>();
            var courses = new Dictionary<string, NormalizedCourse>();
            var instructors = new Dictionary<string, NormalizedInstructor>();
            foreach (var row in tables.Students) students.Add(row.Id, row);
            foreach (var row in tables.Courses) courses.Add(row.Id, row);
            foreach (var row in tables.Instructors) instructors.Add(row.Id, row);
            var result = new List<EnrollmentRecord>();
            foreach (var row in tables.Enrollments)
            {
                var course = courses[row.CourseId];
                result.Add(new EnrollmentRecord(row.StudentId, students[row.StudentId].Name,
                    row.CourseId, course.Title, course.InstructorId, instructors[course.InstructorId].Name, row.Score));
            }
            return result.AsReadOnly();
        }

        private static void RequireText(string text, IReadOnlyList<EnrollmentRecord> source)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Keys and names must contain text.", nameof(source));
        }
    }
}
