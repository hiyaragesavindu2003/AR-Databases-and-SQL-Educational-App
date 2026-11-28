using System;
using System.Linq;
using NUnit.Framework;

namespace ARSQLExplorer.Normalization.Tests
{
    public sealed class NormalizationCalculatorTests
    {
        [Test]
        public void DemoProducesUniqueEntitiesAndKeepsEveryEnrollment()
        {
            var result = NormalizationCalculator.Decompose(NormalizationDemoData.Enrollments);
            Assert.That(result.Students.Count, Is.EqualTo(3));
            Assert.That(result.Courses.Count, Is.EqualTo(3));
            Assert.That(result.Instructors.Count, Is.EqualTo(2));
            Assert.That(result.Enrollments.Count, Is.EqualTo(4));
            Assert.That(result.Enrollments.Count(r => r.StudentId == 101), Is.EqualTo(2));
            Assert.That(result.Courses.Count(r => r.InstructorId == "I1"), Is.EqualTo(2));
        }

        [Test]
        public void ReconstructionIsLosslessIncludingNamesAndScores()
        {
            var source = NormalizationDemoData.Enrollments;
            var reconstructed = NormalizationCalculator.Reconstruct(NormalizationCalculator.Decompose(source));
            Assert.That(reconstructed.Select(Values), Is.EqualTo(source.Select(Values)));
        }

        [Test]
        public void OrderFollowsFirstAppearanceRatherThanSortedKeys()
        {
            var input = NormalizationDemoData.Enrollments.Reverse().ToArray();
            var result = NormalizationCalculator.Decompose(input);
            Assert.That(result.Students.Select(r => r.Id), Is.EqualTo(new[] { 103, 102, 101 }));
            Assert.That(result.Courses.Select(r => r.Id), Is.EqualTo(new[] { "C30", "C10", "C20" }));
            Assert.That(NormalizationCalculator.Reconstruct(result).Select(Values), Is.EqualTo(input.Select(Values)));
        }

        [Test]
        public void EmptyInputProducesEmptyTables()
        {
            var result = NormalizationCalculator.Decompose(Array.Empty<EnrollmentRecord>());
            Assert.That(result.Students, Is.Empty);
            Assert.That(result.Courses, Is.Empty);
            Assert.That(result.Instructors, Is.Empty);
            Assert.That(NormalizationCalculator.Reconstruct(result), Is.Empty);
        }

        [Test]
        public void DuplicateCompositeKeysAreRejected()
        {
            var row = NormalizationDemoData.Enrollments[0];
            Assert.Throws<ArgumentException>(() => NormalizationCalculator.Decompose(new[] { row, row }));
        }

        [TestCase("student")]
        [TestCase("course")]
        [TestCase("instructor")]
        public void ConflictingFunctionalDependenciesAreRejected(string conflict)
        {
            var row = NormalizationDemoData.Enrollments[0];
            var other = conflict == "student"
                ? new EnrollmentRecord(101, "Different", "C99", "Other", "I9", "Other", 10)
                : conflict == "course"
                    ? new EnrollmentRecord(102, "Nimal", "C10", "Different", "I1", "Perera", 10)
                    : new EnrollmentRecord(102, "Nimal", "C20", "Databases", "I1", "Different", 10);
            Assert.Throws<ArgumentException>(() => NormalizationCalculator.Decompose(new[] { row, other }));
        }

        [Test]
        public void NullAndBlankInputsAreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => NormalizationCalculator.Decompose(null));
            Assert.Throws<ArgumentNullException>(() => NormalizationCalculator.Reconstruct(null));
            Assert.Throws<ArgumentException>(() => NormalizationCalculator.Decompose(new EnrollmentRecord[] { null }));
            Assert.Throws<ArgumentException>(() => NormalizationCalculator.Decompose(new[] {
                new EnrollmentRecord(101, "Amal", " ", "SQL", "I1", "Perera", 85) }));
        }

        private static string Values(EnrollmentRecord row) =>
            $"{row.StudentId}|{row.StudentName}|{row.CourseId}|{row.CourseTitle}|{row.InstructorId}|{row.InstructorName}|{row.Score}";
    }
}
