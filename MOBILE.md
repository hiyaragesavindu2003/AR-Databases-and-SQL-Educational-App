# AR SQL Explorer

Open this checkout with Unity 6000.6.6f1. Open **Assets/Scenes/Home.unity**, enter Play Mode and select **Choose a lesson**. Select **Screen** or **AR** for any lesson. In Student table screen mode, select a column heading or value to inspect it. **Reset** clears the selection.

In each lesson, **Menu** returns to the lesson picker. **Home** returns to the opening screen. The Android back button follows the same path.

## AR on Android

Use an ARCore-capable Android device with camera permission. Hold the phone in landscape. Scan a well-lit, textured table or floor and tap an unobstructed area of the camera view.

In all five AR lessons, the board faces the camera after placement. Tap **Focus** to fit it between the controls and follow the phone. Tap **Anchor** to return it to the original spot. Both actions preserve the current step. In normalization, indexing and transactions, **Move** lets you choose a new surface without restarting the lesson.

The first two modules use their own AR scenes. Modules 3–5 share **LessonAR** as an additive camera and tracking scene. Their existing lesson scenes support both screen and AR modes. Keep **Home** first in the build scene list.

## Verification

Run the Unity Test Runner in Edit Mode for model tests and Play Mode for screen navigation and shared AR scene tests. The navigation test invokes button events directly. Verify touch targets and camera tracking separately on hardware.

With the project closed, the following PowerShell command builds an ARM64 APK from the project root using Unity's Android Build Support installation.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.6f1\Editor\Unity.exe'
& $editor -batchmode -quit -projectPath $PWD.Path -buildTarget Android -executeMethod ExplorerBuild.Android -logFile "$PWD\android-build.log" | Out-Host
```

The build entry point checks the configured scenes for missing scripts and writes **Builds/Explorer.apk**.

## Device checklist

- Check the picker and lesson controls in landscape, including devices with display cutouts.
- Place the student table and tap a key and an ordinary cell. Check that their explanations differ.
- Look down at the board, tap **Focus**, then turn away from the surface. Confirm the board stays visible and **Anchor** returns it to its original spot.
- Try each JOIN and check matched and unmatched rows.
- Step through normalization, move the board and confirm the current step remains visible.
- Compare scan and tree counters for each search target.
- Run a successful transfer and a failure after debit. Check that rollback restores both balances.
- Return to the picker after each lesson and verify that the previous camera and controls disappear.
- Check camera denial, loss of tracking, background and resume.
