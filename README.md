# Kaze 1.0.1 - Tempest

[Downloads](https://github.com/dedemann18/kaze-ide/releases/tag/v1.0.1) · [Kaze Language](https://github.com/dedemann18/kaze-language) · [Kaze Core](https://github.com/dedemann18/kaze-core) · [Kaze IDE](https://github.com/dedemann18/kaze-ide)

[Română](README.ro.md)

**Unsaved work** — If any tab has unsaved changes, Kaze asks Windows to pause shutdown, restart or sign-out. Choose Cancel in Windows and save or discard the changes before trying again. Forcing shutdown can still lose work. Check Ctrl+K → Recover a draft after restarting.

Kaze is a programming language and Windows editor designed to make code easy to read. A program is a plain text file ending in `.kz` or `.kaze`. You can print results in the console, build a desktop app or compile a numeric program into an executable.

## Install or update

1. Share **Kaze-Setup.exe** by itself. Use 64-bit Windows 10 or 11 with .NET Framework 4.8. The package is unsigned. Only run a copy from a source you trust.
2. Save your work, close Kaze and run Setup. It checks the current user's install folder and the registered Kaze file handler. It cannot find arbitrary unregistered copies.
3. Confirm to install in `%LOCALAPPDATA%\Programs\Kaze`. Setup adds Kaze IDE to Start and registers both extensions. Windows may ask you to select Kaze as the default. A registered portable copy stays in place. Start the new copy from Start.
4. For updates, run a newer installer. The same version offers repair. Setup refuses a downgrade. It works offline and never checks a server. Keep your projects outside the install folder. Setup replaces its own files, including the guides.

## What's new in Tempest

**1.0.1** restores saved .kaze and .kz tabs in order without running them. The last window you close sets the next session. Double-clicking a file selects it. Close a tab with Ctrl+W to leave it out. Missing files are skipped. The console now trims long output quietly while retaining the complete log for saving.

On a fresh install, **Change** picks a parent folder for a new Kaze subfolder. Run Setup again to update, repair or **Uninstall Kaze**. Removal requires confirmation. You can also clear preferences and build caches. Projects, drafts, saved history, packages and modified guides remain. A separately downloaded portable copy stays in place.

Press **Ctrl+K** for snippets, the drag-and-drop window designer, Markdown documentation from comments above declarations, a custom .ico for managed exports, and local Git status, diff and log. Use Git only in trusted folders. **F12** or Ctrl+click finds the first matching declaration in open files. **F2** renames matching identifiers across open tabs, including fields and other scopes. Review the file list and check changes before saving. Undo works per tab. For files up to 500,000 characters, up to ten prior saves persist in `%LOCALAPPDATA%\Kaze\History` or `KAZE_HOME\History`. Treat these copies as private. External changes break the undo chain.

In Preferences, enable optional startup checks for stable releases from `dedemann18/kaze-ide` on GitHub. You can also check manually. No updates are installed automatically. The check requires a published release.

### Requests

```kaze
+ requests maps
set headers map()
put(headers, "Accept", "application/json")
set response request("GET", "https://example.com/", null, headers, 5000)
print response.status endl
```

Use `get(url)`, `post(url, body)`, `put(url, body)`, `patch(url, body)`, `delete(url)`, `upload(url, path)` or `download(url, path)`. HTTP PUT also has the name `putJson`. Maps and lists become JSON. Text is sent as written. Check `response.ok`, `status`, `headers` and `body`. HTTP errors return responses. Connection failures and timeouts throw. Requests accept HTTPS or loopback HTTP and do not follow redirects. Text responses are UTF-8 up to 8 MiB. Downloads require new filenames. Uploads send raw bytes. Wrap calls in an async function for background work. Read secrets with `env("MY_TOKEN")` and pass them only to the intended service in a header.

List packages with `Kaze.exe packages`. Update with `Kaze.exe update shapes.kz` or use the shared registry with `Kaze.exe update shapes`. The previous module stays in a timestamped backup. Review package source before use.

## Example projects

Open **Examples**, enter a topic and press **Enter** to open the selected program. Press **F5** to run it. Each preview includes a small challenge. Search also works with a filename or part of the code.

| Topic | Try this |
| --- | --- |
| Start here | Use **Double it twice** to pass one function's result into the next call. |
| Play | Make a choice in **River adventure** or add a new card to **Flashcards**. |
| Logic | Compare **First primes** with **Build a prime test**. |
| Data | Change the sentence in **Count words** and check your prediction. |
| Math | Convert temperatures or mix two colors. |
| Projects | Make a rainfall chart or store a reading list in SQLite. |

There are 48 examples. Start with **Movie tickets** in Examples and press F1 to find **Learn by doing**, a sequence of 12 lessons. Save file-based examples in a practice folder first if you want their output beside them. **Save a postcard**, **Plot a week of rain** and **Reading list** create a text file, PNG and SQLite database respectively. For the standalone examples ZIP, extract the files to a writable folder and open `README.md` for the index.

### Release names

Kaze uses `major.minor.bugfix - major version name`. Every 1.x release is called **Tempest**.

- A small fix takes 1.0.0 to **1.0.1 - Tempest**.
- An important feature or a serious bug fix takes 1.0.0 to **1.1.0 - Tempest**. The bugfix number starts over at zero.
- A new major version starts at **2.0.0** with a new name.

Documentation edits alone leave the version unchanged.

Run `Kaze.exe --version` to check your copy.

## Code completion

Start typing or press Ctrl+Space. The bold prefix shows your match. The dimmed text completes it. Use ↑ and ↓ to choose, Tab or Enter to accept and Esc to dismiss. Suggestions use names in scope, functions, library imports and lines you have written before. For a function marked Needs, add the indicated library. Search Libraries by function name to see its signature and explanation.

## Using the IDE

Open **Examples → First primes** and press **F5**. Change the count and run it again. Opening a source file does not run it. Edit on the left and see results in Console. Try **Libraries** to insert an import and see every function signature. **F1** opens the guide.

| Action | Shortcut |
|---|---|
| New, open, save | Ctrl+N, Ctrl+O, Ctrl+S |
| Save as | Ctrl+Shift+S |
| Run or stop | F5 or Ctrl+Enter |
| Stop | Esc |
| Search commands or tabs | Ctrl+K |
| Switch or close tab | Ctrl+Tab, Ctrl+W |

The editor pairs brackets. Type the closing bracket to skip over it. Save large console logs with the console's Save button before running again.

## First program

```kaze
>> 2, 4, 6, 8, 10
fn twice(n) {
    return n * 2
}
set ct limit 5
set i from 1 limit {
    print twice(i) endl
}
```

Read the loop as “for each i from one through five”. Both ends count. Each instruction goes on its own line. Braces group instructions. `>>` begins a comment. A function passes a value back with `return`. Printing displays a value and `endl` starts a new line.

- `set score 0` creates or updates a variable. `ct` prevents reassignment. Use `increase score by 2` or `decrease score`.
- `input name "Name? " age "Age? "` reads one line per name. Prompts are optional. Both forms of input recognize numbers, true, false and null. Other input stays text. Use inputText("Code? ") to keep leading zeros.
- Use +, -, *, /, mod and ** for arithmetic. Compare with `is`, ==, !=, <, <=, > or >=. Combine tests with and, or, not.
- Use `if score > 0 { print score }` and optionally `else`. Try `while score > 0 { decrease score }`, `repeat 3 times { print "!" }` or `i from 5 1 step -1 { print i }`. Use break to exit or continue to skip ahead.

## Lists, vectors, maps and pointers

```kaze
+ lists vectors maps

set items [1, 2]
push(items, 3)
set p &items[0]
set *p 4
print scale(items, 2) endl
set player map()
put(player, "score", 10)
print player["score"] endl
```

Positions start at zero. The pointer p refers to the first item, so writing through it changes the list. The vector result is [8, 4, 6]. Assigning a list shares it. A constant list can still have mutable items. Iterate with `item in items { print item endl }`. Maps use text keys. Use put for a new key and brackets to read or update it.

## Files and errors

```kaze
+ files time
try {
    if not fileExists("hello.txt") {
        writeFile("hello.txt", "Kaze")
    }
    wait(250)
    print readFile("hello.txt") endl
} catch problem {
    print problem endl
}
```

Paths start beside the saved script or exported app. Unsaved tabs use `%LOCALAPPDATA%\Kaze\Files`. Use forward slashes for paths like `C:/Docs/notes.txt`. writeFile replaces contents, appendFile adds text, readLines returns a list and deleteFile permanently removes a file. Run trusted scripts only. They have your Windows file permissions. wait uses milliseconds. Replace old sleep calls with wait.

Click a console error to jump to the line. Read the highlighted code and **Try this**. Check spelling, imports, missing values and brackets first. For example, `sqrt(9)` needs `+ math`. Use `assert x > 0` to check a condition or `throw "Oops"` to report an error. A catch block handles runtime failures.

## Desktop apps

```kaze
+ windows
window("Kaze", 320, 140)
button("ok", "Click", 20, 20, 280, 80)
while nextEvent() is "ok" {
    setText("ok", "Hello!")
}
```

Controls take an ID, text, x, y, width and height in pixels. nextEvent shows the window and waits for a click. It returns the control ID or empty text when closed. One active window is supported. Try **counter.kaze** and **notes.kaze**. Press Ctrl+K → **Export Windows app**. The resulting EXE includes the script and runtime, requires .NET Framework 4.8 and runs without the IDE. Distribute extra data separately. Use textBox and label for I/O. Do not embed secrets.

## Terminal and native builds

```powershell
.\Kaze.exe --info
.\Kaze.exe --run primes.kaze
.\Kaze.exe --native primes.kaze my-primes.exe
.\my-primes.exe
```

Run these from the folder containing Kaze.exe and your script. From the IDE, use Ctrl+K → **Build native console app**. This optional mode needs Clang for MinGW x64 on the build PC. Select clang++.exe when prompted, put it on PATH or set KAZE_CXX to its full path. Setup does not include Clang. Use a fresh output filename.

Native builds translate supported numeric functions, loops, lists, arithmetic and printing to optimized C++. The EXE runs without Kaze or Clang. Use normal Run for pointers, dynamic types, console input, file access and other unsupported features. The normal runtime automatically packs numeric lists and uses CPU vector instructions where possible. Mixed lists and pointers can require extra storage.

## Try the new tools in 0.10.0

Open **Examples → Team scores** and press **F5**. Change the bonus, run again and watch the score. For a drawing you can control with your mouse, try **paint.kaze**. **jobs.kaze** shows background work and **totals.kaze** checks a calculation.

```kaze
fn score(points, bonus = 2) {
    return points + bonus, bonus
}
set age int 16
age += 1
set total, extra score(7)
print "Age {age}, score {total} including {extra} bonus points." endl
```

- Leave out the type to let Kaze infer it. For a checked variable, use `int`, `number`, `text`, `bool`, `list` or `map` after the name. Integers must stay between −9,007,199,254,740,991 and 9,007,199,254,740,991. Use `+=`, `-=`, `*=`, `/=` and `%=` to update a variable.
- Write `{age + 1}` inside a message. Use `{{` and `}}` for literal braces. Defaults come last and accept literal values. Multiple return values form a list.
- Define `struct Player { name, points }`, create `set p Player("Mira", 7)` and read `p.points`. Define choices with `enum Side { home, away }`. Match a value against the choices as shown in **team.kaze**. Records are maps and enum values are names stored as text.
- An `async fn` runs in isolation. Pass simple values, such as numbers and text. Keep input, shared data and calls to other user functions in the main program. Use `set job prepare(21)` followed by `set answer await job`. Output arrives when you await the job. Pending work is cancelled when the main program ends.

### Working with projects

Save a helper beside your program and put `+ "utilities.kz"` on its own line. Imports use each source file's own folder, share names and load once. Save edits in imported tabs before running. Library names still need no quotes, as in `+ math lists`.

Press **Ctrl+K** and choose **Install a local package** to copy a trusted single-file module such as `shapes.kz`. Write `use shapes` to load it. From the command line, `Kaze.exe install shapes.kz` does the same. To share files with a group, set `KAZE_REGISTRY` to an absolute folder you trust. Run `Kaze.exe publish shapes.kz` to copy a file there and `Kaze.exe install shapes` to copy it locally. Neither operation overwrites an existing package. There is no hosted registry, version resolver or automatic download.

| Shortcut | What happens |
| --- | --- |
| Ctrl+Shift+O / Ctrl+B | Open a project folder or toggle the file tree |
| Ctrl+F / Ctrl+H | Search or replace exact text in this file or all open tabs |
| Ctrl+Shift+F / Ctrl+M | Reindent the file or fold and unfold a block |
| F9 / F6 / F10 | Set a breakpoint in the main file, debug or continue, step and inspect variables |
| F7 | Show the 20 most time-consuming lines, including waits, and main-thread allocations. Project profiles use combined line numbers |
| Ctrl+, | Change colors, font size and optional four-second autosave of the active saved file |
| Ctrl+K | Search commands, open a recovery draft or export an app |

Live checks mark the first issue in editable files up to 200,000 characters. Hover over the line for help or a function for its parameters. Drafts are stored locally in `%LOCALAPPDATA%\Kaze\Recovery` while files have unsaved edits. Close normally to clear them. If the editor crashes, use **Recover a draft**.

### Libraries and distribution

**Libraries** lists 46 groups including core, with 264 documented signatures. The new groups cover drawing, keys, mouse, WAV audio, images, charts, physics, matrices, threads, testing, regular expressions, JSON, HTTPS, system information, clipboard, SQLite, ZIP and terminal output. Use `+ database` for SQLite. Pass one statement and a list of values for its `?` placeholders. Network requests require HTTPS. Key and mouse input belong to your own app window.

Choose **Export console app** or run `Kaze.exe --build main.kz myapp.exe` for a Windows console EXE with the full Kaze runtime. **Export Windows app** creates an app with its own window. Both include the expanded program as readable source and need .NET Framework 4.8. Copy external assets separately. No Kaze installation is required on the receiving PC.

**Build native console app** supports a smaller numeric subset. Its local cache stores up to 16 builds under `%LOCALAPPDATA%\Kaze\Builds`. A change in the generated program, compiler path or timestamp, or build flags triggers a new build. Clear the folder after other toolchain changes. `KAZE_HOME` overrides the base directory for builds and packages. Kaze optimizes simple arithmetic, inlines selected one-argument functions, skips unreachable instructions and automatically divides large matrix products across CPU cores. Debugging and profiling add overhead.


## Benchmarks

Kaze Language **1.0.0 - Tempest** and 11 other implementations ran the same three tasks on an AMD Ryzen 7 7800X3D running Windows x64. These are **median milliseconds**. Lower is faster.

| Language | Count primes | Sum square roots | Build and sum a list | Launch + primes |
|---|---:|---:|---:|---:|
| Java | 1.315 | 0.445 | 0.267 | 122.15 |
| Rust | 1.335 | 0.447 | 0.153 | 36.74 |
| C++ | 1.341 | 0.447 | 0.148 | 28.85 |
| C | 1.343 | 0.446 | 0.078 | 26.10 |
| C# | 1.344 | 0.447 | 0.190 | 51.39 |
| JavaScript | 1.366 | 0.447 | 0.272 | 82.95 |
| TypeScript | 1.380 | 0.447 | 0.253 | 106.72 |
| Go | 1.610 | 0.442 | 0.110 | 36.36 |
| **Kaze** | **2.679** | **0.363** | **0.275** | **116.87** |
| PHP | 22.596 | 4.630 | 3.252 | 84.94 |
| Python | 30.635 | 8.993 | 4.975 | 88.29 |
| PowerShell | 41.178 | 259.822 | 11.456 | 424.22 |

The first three columns cover 45 timed runs per task after warmup. We counted primes through 50,000 by trial division, summed 200,000 square roots, and built and summed a list of 100,000 numbers. The final column includes starting the process, counting primes, printing the result and exiting across nine launches. Build time is excluded.

Kaze had the lowest median for square roots. Rust and C++ took about half as long as Kaze to count primes. These results depend on the workload, runtime and hardware. JavaScript and TypeScript both ran on Node.js.

**Native export** made the biggest difference to launch time. In a separate nine-launch test, the same prime program took 27.30 ms as a Kaze IDE native export, 110.49 ms through the Kaze CLI, 27.16 ms in C++ and 32.55 ms in Rust.

[Run the tests and see compiler versions](benchmarks/README.md) · [Results](benchmarks/results.csv) · [Raw timings](benchmarks/samples.json) · [Native export timings](benchmarks/native.json)

## Source and tests

From the extracted source archive on Windows with .NET Framework 4.8, PowerShell and Node.js for the regression suite, run

```powershell
.\work\native\build.ps1 -Destination '..\..\outputs\Kaze.exe'
.\work\setup\build.ps1
.\work\setup\build.ps1 -Test
node work/check.js
node work/check-examples.js
.\work\release-tests.ps1
.\outputs\Kaze.exe --run work/packed-tests.kaze
```

The build produces outputs/Kaze.exe and outputs/Kaze-Setup.exe. The setup test uses a temporary folder and a previous version number. The editor lives in work/native/Kaze.cs and Editor.cs. Compiler.cs parses programs, Runtime.cs and Libraries.cs provide operations, Values.cs handles lists, Windows.cs manages controls and Native.cs plus Console.cpp implement native builds. Use work/speed.ps1 for local benchmarks. Timings depend on the machine and workload. ThirdParty.txt contains the vector library license.
