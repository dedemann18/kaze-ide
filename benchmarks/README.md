# Kaze 1.0.0 - Tempest performance comparison

Tested on an AMD Ryzen 7 7800X3D, Windows x64 build 26300. The comparison group is [GitHub Octoverse 2024](https://github.blog/news-insights/octoverse/octoverse-2024/) plus Rust. PowerShell represents Shell. Popularity determines inclusion only.

## Running it again on Windows

Extract [Kaze Language 1.0.0 for Windows](https://github.com/dedemann18/kaze-language/releases/tag/v1.0.0) and copy kaze-language.exe here as Kaze.exe. Its SHA256 was 5786126889C792DF2AAD977A5EDC08FB71EEC7734F0ECDDC254D874EF2CEB18F. This is the command-line release. The similarly named editor is a separate application.

With the tools below on PATH, run these commands from this directory in PowerShell.

    ./build.ps1
    node run.cjs --check
    node run.cjs

The last command replaces samples.json and results.csv. All times are milliseconds. The JSON stores measured samples only. The CSV stores the medians.

## Tools

Clang and Clang++ 23.1.5 MSYS2 clang64 -O3 -static, Rust 1.88.0 Windows GNU -O with rust-mingw, Go 1.24.4 default release build, Amazon Corretto Java 21.0.13.1, C# using Windows .NET Framework 4.8 CLR 4.8.10011.0 /optimize+, Node 24.22.3 for both JS and directly executed TS, MSYS2 CPython 3.14.10, PHP CLI 8.3.15 -n, PowerShell 7.6.9 without profile. No global installation is required. The C# comparison uses Kaze's framework generation. Modern .NET may differ.

## What was measured

- Count primes through 50,000 by trial division from 2 through the square root, stopping at the first divisor. Expected 5,133.
- Sum square roots of integers 1 through 200,000 in order. Expected 59628702.79899978 within 0.00001.
- Build a numeric sequence from 1 through 100,000, then sum its elements. Expected 5,000,050,000. Uses reserved capacity or sized buffers where available. Kaze optimizes its simple push loop. Allocation, storage types, garbage collection and release costs vary by runtime.

Each language gets three sessions per workload. The driver rotates order, discards nine warmups in each session and measures 15 more executions. It checks every output. It also measures nine fresh process launches per language, including running primes, writing output and exiting. Windows process creation overhead is included. This is neither cold disk boot nor isolated startup. Build time is excluded.

Kaze's warm adapter loads the release assembly, compiles each script once and times the delegate including capture of one formatted output. Other warm tests end before printing. Kaze scripts use fixed bounds, others use command-line sizes. The normal Kaze CLI is used directly for fresh launches. TypeScript runs through Node's type stripping and shares V8 with JavaScript. These microbenchmarks do not cover general application performance, IO or memory. Small timing differences can be noise.

## Optional separate native comparison
With Clang++ configured, use the Kaze IDE 1.0.0 executable from another directory to run --native bench-primes.kaze prime-native.exe. Run node native.cjs from this folder. This compares four fresh processes with one discarded run and nine timed launches each in rotating order. Build time is excluded. See native.json for times. All four must print 5133 as their final value.
