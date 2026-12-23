# Jackpot

A three-reel arcade game built around the supplied pixel-art cabinet, lever and four symbols. Start with 40 virtual credits. Only the three symbols on the center line count. A paid spin costs one credit, and matching all three awards the amount shown below.

**Build status**  
The Unity C# project targets 2022.3.62f1. The included [offline WebGL game](Build/WebGL/index.html) is a separate JavaScript implementation with the same rules and artwork. It was tested in a browser. Unity Editor import, Play Mode and the Unity-generated WebGL export remain unverified because the development machine lacked a licensed Editor.

## Play the browser version

Download the repository ZIP, extract it and open `Build/WebGL/index.html` in a modern browser. All artwork is embedded. The renderer uses WebGL with a Canvas 2D fallback. To serve it locally, run `python -m http.server 8000 --directory Build/WebGL` from the repository root and open [localhost](http://localhost:8000).

- Click **Spin**, click the red lever or press **Space**.
- Use **Sound** or **M** to mute the chimes.
- Free spins are used before paid spins. **Play Again** resets an exhausted session to 40 credits.

| Three matching symbols | Credits awarded | Bonus |
| --- | ---: | --- |
| Seven | 24 | Two free spins |
| BAR | 16 | |
| Bell | 10 | |
| Cherries | 6 | |

Each reel has four equally likely stops. Four of the 64 possible triples win, giving a 1 in 16 chance per spin. The two free spins can trigger further bonuses. The credits have no cash value.

## Run in Unity

1. Add the repository root to Unity Hub. Use Unity 2022.3.62f1 with **WebGL Build Support** installed.
2. Open [Jackpot.unity](Assets/Scenes/Jackpot.unity) and press Play. The scene references [SlotMachine.prefab](Assets/Prefabs/SlotMachine.prefab). The controller creates the UI at runtime.
3. To export, switch the build target to WebGL and choose **Jackpot → Build WebGL**. The [build script](Assets/Editor/WebBuild.cs) writes an uncompressed player to `Build/UnityWebGL`, keeping the browser companion separate.
4. Run `python -m http.server 8000 --directory Build/UnityWebGL` and visit [localhost](http://localhost:8000). Use HTTP for the Unity player.

For a command-line export on Windows with an activated Editor, run this from the repository root in PowerShell.

```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe" -batchmode -quit -projectPath "$PWD" -buildTarget WebGL -executeMethod WebBuild.Export -logFile "$PWD\webgl.log"
```

## Design notes

- [SlotGame](Assets/Scripts/SlotGame.cs) debits once and draws three independent stops at spin start. Settlement is guarded against repeated calls. The injected random function permits deterministic testing without changing production odds.
- [ReelMotion](Assets/Scripts/ReelMotion.cs) adds whole rotations to the distance to each selected stop. Cubic easing accelerates and decelerates the strip. Reels stop at 1.25, 1.57 and 1.89 seconds. Snapping to integer positions eliminates accumulated drift.
- [SlotView](Assets/Scripts/SlotView.cs) reuses five masked tiles per reel on a 1120 × 660 design grid. Point filtering preserves the edges of the supplied sprites.
- [SlotController](Assets/Scripts/SlotController.cs) coordinates inputs, animations, payout feedback and synthesized sounds. The browser companion has its own rendering and input code in [Browser](Browser). Rebuild it with `python Browser/build.py`.
- Cabinet and symbol PNGs come from the assignment's Slot Machine asset pack. No third-party audio files are required.

## Verification

Run the standalone C# tests from PowerShell on Windows with the .NET Framework compiler.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:Rules.exe Assets\Scripts\SlotGame.cs Assets\Scripts\ReelMotion.cs Tests\Rules.cs
.\Rules.exe
node Tests/Browser.cjs
```

The C# suite checks all 64 outcomes, 192 reel stops, duplicate settlement, free spins and exhaustion. The Node test exercises the packaged browser game against controlled inputs and a simulated clock. Both passed. The manual browser check covered the spin button, lever, mute control, credit deduction and input lockout.

For a Unity smoke test, verify that the three center symbols align with the side markers at different Game view sizes. Repeatedly press Space during a spin and check that only one credit is deducted. Compare a matching result to the paytable and verify that a triple seven enables two free spins.
