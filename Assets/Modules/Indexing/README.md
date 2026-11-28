# Module 4: Indexing - desktop lesson

Open `Assets/Scenes/Indexing_EditorTest.unity`, choose a 16:9 Game view and enter Play Mode. This isolated scene is not added to any build profile. It has one camera, light, Canvas, Input System EventSystem and controller. The base table and eight-node index are generated once at runtime and remain stationary when changing queries.

## Learning objectives

1. Trace a unique-key equality lookup through a full scan and an index, explaining why branches can be skipped.
2. Compare key comparisons and explain why a non-covering index requires an extra base-row fetch and is not always beneficial.

Linked to: Database Systems. Lesson text and selectable keys are stored in `Content/IndexingLesson.asset`.

## What the model means

- Student_ID is unique in this teaching dataset. A full scan may stop at its first match; this would not be correct for an unrestricted non-unique lookup.
- The base table keeps its original, deliberately unsorted order. Row numbers represent illustrative storage positions, not a SQL ordering guarantee.
- The index is a balanced **binary search tree teaching model**, not a database B-tree/B+ tree implementation. It stores a key and a pointer to the original row. Names are fetched from the base table.
- The index is constructed before playback. Setup, storage, maintenance, caching, concurrency, optimizer decisions and page I/O are not simulated. The comparisons are not measured runtimes or disk reads.
- Real relational systems commonly use page-based B-tree/B+ tree indexes. An index does not guarantee that the optimizer will choose an index scan. A primary/unique constraint may already have an index in a real database; this lesson's uniqueness is a model rule.
- Illustrative SQL is displayed, not executed. WHERE is highlighted during comparisons; SELECT is highlighted when a matching row is available.

## Controls

Choose **Find 107**, **Find 101**, or **Find 109**. Each selection resets both traces and clears prior highlights and the temporary row pointer.

**Next Step** advances each unfinished access path by one operation. The matching index comparison and the subsequent base-row fetch are separate operations. The two methods can finish at different steps; these are paired teaching steps, not concurrent database execution.

**Show All** completes both methods immediately. **Reset** clears highlights, counters and the temporary row pointer while retaining the selected key. Repeated actions do not instantiate more tables, index nodes, UI controls or materials.

Prediction buttons ask which method checks fewer keys. They intentionally compare key comparisons alone; the index also needs one fetch on a match. These formative checks do not store assessment scores.

Blue means visited, green means a match, and amber marks the exhausted search endpoint once both methods finish. Text, counters and the displayed result also explain the outcome, so meaning is not conveyed by color alone.

| Target | Full scan comparisons | Index comparisons | Index base-row fetches | Result |
| --- | --- | --- | --- | --- |
| 107 | 7 | 3 | 1 | Ishara |
| 101 | 2 | 3 | 1 | Amal |
| 109 | 8 | 4 | 0 | No rows |

## Architecture and preservation

- `Runtime/IndexSearch.cs`: immutable data, balanced-tree construction and deterministic traces independent of Unity.
- `Runtime/IndexPlayback.cs`: bounded progression, separate fetch, Show All and Reset.
- `Runtime/Views/IndexingVisualization.cs`: generic Module 2 `JoinRowView` rendering, tree nodes and local-coordinate connection lines. No Module 2 files are changed and no JOIN calculation/playback is reused as search logic.
- `Runtime/Views/IndexingController.cs`: desktop controls, explanations, prediction feedback and counters.
- `Runtime/Views/IndexingLesson.cs`: editable lesson content asset type.
- `Rendering/Indexing_Unlit.mat`: separate URP-compatible material, explicitly referenced with the existing TMP font. Private text-material copies avoid modifying the shared font.

Module 4 branches from `main`, independently of the Module 3 branch. Module 3 remains on `module-3-normalization`; it is not merged as part of this module. Module 1, Module 2, build lists and global rendering/XR/Android settings must remain unchanged.

## Verification

Unity: Window > General > Test Runner > EditMode > `ARSQLExplorer.Indexing.EditorTests`. Ten cases cover known/missing keys, comparison counts, original-row pointers, stable physical order, snapshot safety, bounds, separate fetch, Reset/Show All, empty/extreme input and invalid/duplicate keys. Also run the existing 19 SQL JOIN calculator/playback tests.

Manual Play Mode checks at 1920x1080 and 1280x720:

1. Verify one base table, eight tree nodes and nine buttons; no red Console errors or hidden labels.
2. For 107, trace index keys 104 -> 106 -> 107, then the green pointer to base row 7. The base scan must check seven rows. Both results must say Ishara.
3. For 101, verify the scan finishes after two rows while the index compares three keys and then fetches row 2. The scan uses fewer comparisons here.
4. For 109, verify eight scan comparisons, four index comparisons, zero fetches and zero result rows. No green row pointer should remain.
5. Test all prediction answers, repeated Next Step after completion, Show All, repeated Reset and switching targets mid-playback. No stale pointer, duplicate rows or extra controls should appear.
6. Confirm text, panels, result labels and the complete index fit at 16:9. Check tree edges and the green pointer are visible with the project's current URP pipeline.

### Verification performed

Unity 6000.6.6f1: all 29 EditMode tests on this branch passed (19 SQL JOIN + 10 indexing cases). Actual Play Mode inspection at 1280x720 verified all nine buttons, the 104 -> 106 -> 107 traversal and separate row fetch, all three query results/counts, reset, query switching, prediction feedback, visible connection lines and the complete layout. No red Console errors or warnings were observed during this run. This is not an exhaustive stress test or Android verification.

The visualization root declares GameObject serializedVersion 6, and the desktop camera opts out of XR locally. Original AR scenes and global XR settings are unchanged. Keep Game view zoom fitted to the window; excess zoom crops the preview even when the layout itself fits.

This is a first desktop lesson. Android AR placement, mobile layout, narration/subtitles, persisted assessments and menu integration are not implemented here.

AI assistance: implemented with OpenAI Codex. Review and understand the code, disclose assistance in the assignment, and obtain lecturer review before learner testing.
