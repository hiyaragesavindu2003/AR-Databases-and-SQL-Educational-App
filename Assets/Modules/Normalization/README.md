# Module 3: Normalisation - desktop lesson

Open `Assets/Scenes/Normalization_EditorTest.unity`, select a 16:9 Game view, then enter Play Mode. The scene has one desktop camera, light, Input System EventSystem and Canvas. Tables and controls are generated once the lesson starts. It is not added to any build profile or the global scene list.

## Learning objectives

1. Identify partial and transitive dependencies using the declared functional dependencies.
2. Explain how a lossless decomposition from 1NF to 2NF to 3NF prevents inconsistent updates.

Assumptions: one instructor per course, one enrolment per student/course; Student_ID determines Name; Course_ID determines Title and Instructor_ID; Instructor_ID determines Instructor; the composite enrolment key determines Score. These are domain rules, not conclusions inferred just from this small dataset. The initial table is already in 1NF: repeated values across rows do not violate 1NF.

## Controls and expected results

- **Next Step:** advance through the five stages. Stage 2 highlights Student 101's two source rows; stage 4 highlights the two courses sharing instructor I1. Explanations state the anomaly and the currently highlighted SQL line changes with the stage.
- **Show 3NF:** jump directly to the final four tables: 3 Students, 3 Courses, 4 Enrolments and 2 Instructors.
- **Reset:** return to the original four-row 1NF table. Generated tables are disabled immediately before destruction, preventing visible duplicate tables while Unity finishes its frame.
- **Dependency answers:** select partial or transitive dependency and receive contextual feedback. These are formative checks, not persisted quiz scores.

SQL is illustrative and is not executed. CREATE TABLE AS examples explain data extraction; they do not automatically declare keys or enforce the displayed constraints. A production SQL implementation also needs explicit PK/FK constraints and migration steps.

## Architecture

- `Runtime/NormalizationData.cs`: immutable typed demonstration records.
- `Runtime/NormalizationCalculator.cs`: Unity-independent decomposition and reconstruction; rejects inconsistent functional dependencies and duplicate composite keys. Output ordering follows first appearance in the input.
- `Runtime/Views/NormalizationLesson.cs` and `Content/NormalizationLesson.asset`: editable lesson content, SQL and highlighted line per stage.
- `Runtime/Views/NormalizationController.cs`: lesson progression, generic table data and desktop UI.
- `Runtime/Views/NormalizationTableView.cs`: uses the existing Module 2 `JoinRowView` renderer without changing Module 2. No JOIN calculator or playback logic is duplicated.
- `Rendering/Normalization_Unlit.mat`: separate URP Unlit material. The font is explicitly referenced; a private text-material copy fixes face tint locally without editing the shared font.

## Tests and manual verification

In Unity, open Window > General > Test Runner, select EditMode and run `ARSQLExplorer.Normalization.EditorTests`. Nine cases cover entity counts, both Student 101 enrolments, shared instructors, lossless reconstruction including scores, deterministic ordering, empty input, duplicate keys, conflicting dependencies and invalid input. Also run the existing 19 SQL JOIN cases.

Manual checks at 1920x1080 and 1280x720:

1. No red Console errors on entering Play Mode; all text, column headings and five buttons are visible.
2. Step through all five stages. Expect table counts 1, 1, 3, 3 and 4. Verify amber row highlights only at the two dependency stages.
3. Test both answers at each stage. Correctness and hints must change when moving from partial to transitive dependencies.
4. Test Show 3NF and Reset repeatedly, including immediately after Next Step. Check that no duplicate tables or controls remain.
5. Verify the final Enrolments scores are 85, 78, 72 and 90, with two enrolments for Student 101.
6. Exit Play Mode and reopen the original Module 1/2 scenes to confirm their behavior is unchanged.

## Current scope

Unity 6000.6.6f1 verification: all 28 EditMode tests on this branch passed (19 SQL JOIN + 9 normalisation cases). Actual Play Mode inspection at 1280x720 verified all five lesson stages, all five buttons, both dependency highlights, correct/incorrect answer feedback, Reset, Show 3NF, the four final tables and readable SQL. No red Console errors or warnings were observed during this run. This does not cover all resolutions, stress testing or Android behavior.

The visualization root declares GameObject serializedVersion 6, and the desktop camera opts out of XR locally. Global XR settings and original AR scenes are unchanged. Fit the Game view zoom to its window; excessive preview zoom can crop otherwise correctly positioned controls.

This is the first desktop implementation of Module 3, not a completed Android AR module. AR placement, narration/subtitles, mobile layout, animated decomposition, persistent assessment, menu integration and broader learner evaluation remain future stages. No AR/profile/graphics settings are changed.

Implementation was developed with AI assistance (OpenAI Codex). Review the code and learning content, disclose assistance in the assignment, and obtain lecturer review before learner evaluation. Do not present standalone tests as Unity or Android runtime verification.
