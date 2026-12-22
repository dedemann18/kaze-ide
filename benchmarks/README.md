# Reproducing the Windows benchmarks

Measurements for Kaze Language 1.0.1 and Core 1.0.1 versus their 1.0.0 releases. Native export used Kaze IDE 1.0.2. The machine was a Ryzen 7 7800X3D running Windows x64 build 26300. The comparison group follows [GitHub Octoverse 2024](https://github.blog/news-insights/octoverse/octoverse-2024/) plus Rust, with PowerShell for Shell. Popularity determines inclusion only.

## Run locally

Use a clean copy of this folder. From [Language releases](https://github.com/dedemann18/kaze-language/releases) and [Core releases](https://github.com/dedemann18/kaze-core/releases), extract the four Windows CLI executables into this directory using these filenames.

| Release | Local name | Results key |
|---|---|---|
| Language 1.0.1 | Kaze.exe | Kaze |
| Language 1.0.0 | previous.exe | Previous |
| Core 1.0.1 | core.exe | Core |
| Core 1.0.0 | kaze-core.exe | OldCore |

Keep the desktop IDE in a separate folder. Open PowerShell 7 in the benchmark folder, put the tools listed below on PATH and run

~~~powershell
./build.ps1
node run.cjs --check
node run.cjs
./resources.ps1 -IDE C:\path\to\IDE\Kaze.exe
~~~

The scripts regenerate the samples and summaries in this directory. The fixture, scratch directories, binaries and class files are local build outputs. The two Core builds run the prime and branch tests. They lack the optional math, lists, files and strings groups needed by the other scripts.

## Additional workloads and measurement limits

- Branching runs 200,000 iterations. If i mod 17 is below 8, add i mod 97, otherwise subtract i mod 13. Expected 3,882,125.
- Read a generated 256 KiB ASCII file and return its length. The search variant reads the same file then locates END! at offset 262,140. These warm file tests generally use the filesystem cache. Some languages decode UTF-8 while others operate on bytes. Read and search are timed separately, so a small reversal is possible.
- **startup.csv** measures a fresh process running `print 1` from PowerShell, one warmup then 15 runs. **memory.csv** reports sampled peak process working set during a single prime run, three launches per implementation. These include runtime memory, depend on the OS and can miss the final peak.
- **compile.csv** records three native builds from empty Kaze caches, each followed by a cached build. This includes launching the IDE in command-line mode. **native.json** compares prime launches after one warmup, with nine measurements per executable. Build time is excluded from that launch test.
- The raw warm and fresh timings are in [samples.json](samples.json). [results.csv](results.csv) gives medians. Empty fields mean unsupported. Warm timings are milliseconds. Memory is in MiB.

## Tools

Clang and Clang++ 23.1.5 MSYS2 clang64 -O3 -static, Rust 1.88.0 Windows GNU -O with rust-mingw, Go 1.24.4 default release build, Amazon Corretto Java 21.0.13.1, C# using Windows .NET Framework 4.8 CLR 4.8.10011.0 /optimize+, Node 24.22.3 for both JS and directly executed TS, MSYS2 CPython 3.14.10, PHP CLI 8.3.15 -n, PowerShell 7.6.9 without profile. No global installation is required. The C# comparison uses Kaze's framework generation. Modern .NET may differ.

## What was measured

- Count primes through 50,000 by trial division from 2 through the square root, stopping at the first divisor. Expected 5,133.
- Sum square roots of integers 1 through 200,000 in order. Expected 59628702.79899978 within 0.00001.
- Build a numeric sequence from 1 through 100,000, then sum its elements. Expected 5,000,050,000. Uses reserved capacity or sized buffers where available. Kaze optimizes its simple push loop. Allocation, storage types, garbage collection and release costs vary by runtime.

Each language gets three sessions per workload. The driver rotates order, discards nine warmups in each session and measures 15 more executions. It checks every output. It also measures nine fresh process launches per language, including running primes, writing output and exiting. Windows process creation overhead is included. This is neither cold disk boot nor isolated startup. Build time is excluded.

Kaze's warm adapter loads the release assembly, compiles each script once and times the delegate including capture of one formatted output. Other warm tests end before printing. Kaze scripts use fixed bounds, others use command-line sizes. The normal Kaze CLI is used directly for fresh launches. TypeScript runs through Node's type stripping and shares V8 with JavaScript. These microbenchmarks do not cover general application performance, sustained disk throughput or allocation counts. Small timing differences can be noise.
