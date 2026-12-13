# Module 5: Transactions - desktop lesson

Open `Assets/Scenes/Transactions_EditorTest.unity`, choose a 16:9 Game view and enter Play Mode. The isolated scene has one desktop camera, light, Canvas, Input System EventSystem and controller. Three tables are generated: committed accounts, the transaction's working view and a teaching journal. No build profile or global scene list is changed.

## Learning objectives

1. Trace BEGIN, two pending UPDATE operations and COMMIT, distinguishing working changes from committed data.
2. Predict and explain how ROLLBACK prevents a partial transfer from becoming the committed result.

Linked to: Database Systems. The two fictional accounts start at 1000.00 and 500.00. The transfer amount is 200.00. These editable sample values and lesson text are stored in `Content/TransactionLesson.asset`.

## Scenarios and controls

**Successful transfer:** choose this scenario, then press Next Step four times:

| Operation | Working Account 1 / 2 | Committed Account 1 / 2 |
| --- | --- | --- |
| BEGIN | 1000 / 500 | 1000 / 500 |
| Debit Account 1 | 800 / 500 | 1000 / 500 |
| Credit Account 2 | 800 / 700 | 1000 / 500 |
| COMMIT | 800 / 700 | 800 / 700 |

**Failure after debit:** choose this scenario, then press Next Step three times. BEGIN and debit run; a simulated application failure before the credit triggers ROLLBACK. Working balances return to 1000 / 500 and committed balances never change. The teaching journal contains BEGIN, DEBIT, ROLLBACK; there is no CREDIT or COMMIT.

**ROLLBACK** can also be chosen manually after BEGIN, debit or credit. It cancels all pending updates. It is disabled before BEGIN and after either terminal outcome. COMMIT cannot run after only a debit in this transfer model.

**Show All** completes the selected scenario immediately. Repeated Show All or Next Step after completion cannot repeat the transfer. **Restart demo** clears the teaching journal and reloads the initial fixtures without changing the scenario. Switching scenario also reloads the fixtures. Restarting a demo is not SQL ROLLBACK and does not imply that a real COMMIT can be undone by ROLLBACK.

Two prediction buttons ask which committed balance pair remains at the end of the selected scenario. Manual ROLLBACK changes the expected answer to the original pair. Feedback is formative and is not persisted as an assessment score.

Blue rows mean pending changes, amber means an incomplete/restored working state, and green means committed changes. State text, balances and explanations accompany the colors. The highlighted SQL follows the current operation; SQL is illustrative, not executed.

## Technical scope and accuracy

- `Runtime/TransferTransaction.cs` is an immutable-journal, decimal-money, state-guarded in-memory model. Committed balances update only after both operations complete. Insufficient funds cannot publish a partial transfer.
- `Runtime/TransferPlayback.cs` drives deterministic success/failure sequences. Insufficient funds during playback triggers rollback. It contains no rendering or Unity references.
- `Runtime/Views/TransactionVisualization.cs` uses the existing generic Module 2 `JoinRowView` renderer without changing Module 2. Tables rebuild only on explicit steps; old children are disabled before end-of-frame destruction to prevent visible duplicates. Font/material resources are initialized once.
- `Runtime/Views/TransactionController.cs` owns desktop controls, highlighted SQL, state explanations and prediction feedback.
- `Runtime/Views/TransactionLesson.cs` defines the editable lesson asset.
- `Rendering/Transactions_Unlit.mat` is a separate explicitly referenced URP material. The TMP font is explicitly referenced; private text-material copies leave the shared font unchanged.

The teaching journal is an explanatory trace, not a write-ahead log or recovery mechanism. No SQL engine, real disk durability, concurrent transactions, isolation levels, deadlock handling or crash recovery is implemented. The working view demonstrates pending changes; it does not prove any real database isolation behavior. The temporary decrease in the working total after the debit is an intermediate operation, not a committed transfer. The final committed total remains 1500.00 in both scenarios.

Module 5 branches independently from `main`. Module 3 remains on `module-3-normalization`; Module 4 remains on `module-4-indexing`. These branches are not merged here. Existing Module 1/2 assets, Android AR scenes, rendering, XR, quality settings and build profiles remain unchanged.

## Tests and manual verification

Unity: Window > General > Test Runner > EditMode > `ARSQLExplorer.Transactions.EditorTests`. Twelve cases cover pending-state separation, atomic publication, rollback from three stages, simulated failure, invalid/duplicate operations, insufficient funds, exact decimal balances, journal snapshots, repeated Show All, restart and invalid configuration. Also run the 19 existing SQL JOIN calculator/playback tests.

Manual Play Mode checks at 1920x1080 and 1280x720:

1. No red Console errors. Check the three tables, eight buttons, highlighted SQL, prediction text and full teaching journal are readable.
2. Step through success and compare every balance with the table above. Committed balances must remain unchanged until step four.
3. Step through the simulated failure. Verify the debit is cancelled, Account 2 is never credited and the final committed pair is 1000 / 500.
4. Manually roll back after BEGIN, debit and credit. Check both pending balances restore and the correct prediction becomes the original pair.
5. Confirm ROLLBACK is disabled after COMMIT and no further Next Step/Show All can apply another debit or credit.
6. Repeatedly restart, use Show All and switch scenarios mid-playback. Check there are no duplicate tables, rows, controls, stale colors or accumulated journal entries.
7. Verify all panels and the fourth journal row remain within the central 16:9 view. Labels should explain the state without depending on color alone.

### Verification performed

Unity 6000.6.6f1: all 31 EditMode tests on this branch passed (19 SQL JOIN + 12 transaction cases). Actual Play Mode inspection at 1280x720 verified all eight buttons, the four successful transfer stages, failure/Show All, restart, scenario switching, manual rollback after BEGIN, prediction feedback, three tables and readable SQL. No red Console errors were observed. These checks do not cover every manual case listed above or Android behavior.

The visualization root now declares GameObject serializedVersion 6, restoring its name and avoiding an old-format import warning. The desktop camera opts out of XR locally; global XR settings and AR scenes are unchanged. AR Foundation emitted duplicate XRSimulation subsystem-registration warnings on re-entering Play Mode; this package-level behavior remains unresolved and was not suppressed.

This is the first desktop lesson. Android AR placement, mobile layout, narration/subtitles, persistent assessment and navigation/menu integration are not included.

AI assistance: developed with OpenAI Codex. Review and understand the implementation, disclose assistance in the assignment, and obtain lecturer review before learner evaluation.
