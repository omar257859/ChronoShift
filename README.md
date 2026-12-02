# ChronoShift

2D action-adventure platformer (university project). **Unity 2021.3.10f1** — use exactly this version.

Level 1 (Ancient Egypt) is done: open `Assets/Scenes/Intro` and press Play.
Full explanation: `ChronoShift_Level1_Guide.docx` and `ChronoShift_Build_From_Zero_Guide.docx`.

## First time on a new PC

1. Install **Git for Windows** (it includes Git LFS) and **Unity Hub** + editor **2021.3.10f1**.
2. Get the project (in a short path, e.g. `D:\Projects`, NOT inside a very deep folder):
   ```
   git lfs install
   git clone https://github.com/omar257859/ChronoShift.git
   ```
3. Unity Hub → **Add** → pick the `ChronoShift` folder. The first open takes a few minutes (Unity rebuilds `Library`).
4. Optional, better scene merges — run once inside the project folder:
   ```
   git config merge.unityyamlmerge.name "Unity SmartMerge"
   git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/2021.3.10f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
   ```

## Every day

```
git pull                      # 1. before you start: get your friends' work
# ... work in Unity, save the scene (Ctrl+S) ...
git add -A
git commit -m "what I did"    # 2. save your work locally
git pull                      # 3. get anything new before sending
git push                      # 4. send your work to GitHub
```

## Team rules (avoid conflicts)

- **One person per scene at a time.** Scenes (`.unity`) are big text files and are hard to merge. Say in the group chat: "I'm working on Level2".
- Each level gets **its own scene** (`Level2`, `Level3`, ...) so people rarely touch the same file.
- Always commit the **`.meta` file** together with its asset (Git does this automatically with `git add -A`).
- Never commit `Library/`, `Builds/`, `Temp/` (already in `.gitignore`).
- `ChronoShift > Build Level 1 + Main Menu` **rebuilds Level1 and MainMenu from scratch** — only run it if you mean to.
- Put the game `.exe` (zip of `Builds/Windows`) in **GitHub → Releases**, not in a commit.

## Folders

| Folder | What |
| --- | --- |
| `Assets/Scripts` | All game code (Player, Enemies, Traps, Level, UI, Core, Testing) |
| `Assets/Editor` | `ChronoShiftBuilder.cs` — menu ChronoShift > Build ... |
| `Assets/ChronoShiftArt` | Team art packs (characters, Egypt environment, backgrounds) |
| `Assets/Prefabs`, `Assets/Scenes` | Prefabs and scenes (Intro, MainMenu, Level1) |
| `Assets/Audio`, `Assets/Video` | Music / sound effects, intro video (`Intro.mp4`) |
