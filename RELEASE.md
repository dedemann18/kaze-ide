# Gust beta release checklist

Build from a clean checkout with PowerShell 7 and .NET Framework 4.8 using ./build.ps1. Run node work/check.js, node work/check-examples.js, node work/requests-test.js and ./work/release-tests.ps1. The installer test works in a temporary directory. Windows integration still needs a clean PC or VM.

## Release gates

- Confirm GitHub ownership of dedemann18/kaze-ide, dedemann18/kaze-language and dedemann18/kaze-core before pushing. Use version tags such as v0.12.0. Keep early releases marked prerelease. The stable update checker will intentionally ignore them.
- Verify each CI target on a clean runner. Test the installer on Windows 10 and 11 with and without a previous install. Check custom paths, file associations, reboot recovery and uninstall. Try a modified guide, a project in the install directory and a separate portable copy.
- Review network error handling, package trust, process cancellation, file writes and native library loading. Test a controlled HTTPS service with non-sensitive fixtures. Local loopback tests cover the request adapter. No external audit has been performed.
- Artifacts are unsigned. For production, sign the editor with a protected publisher certificate before packaging, run the setup build again, then sign the final installer. Verify both signatures on a clean machine. Keep signing keys outside the repository.
- Publish the tested installer and checksums only after approval. Include the MIT and third-party notices. Avoid claiming speed records.

## Performance

Run ./work/speed.ps1 gust for an initial run and the median of 15 warmed runs per case with output checked for consistency. ./work/validate-next.ps1 compares eight supported native programs against regular execution when Clang is configured. Program startup, native build time and warm runtime are separate measurements.

## Repository layout

This IDE snapshot includes the matching language runtime under work/native so offline builds and exported applications work without a network dependency. Keep the shared compiler and runtime in sync with kaze-language when changing the language. The separate kaze-core tree contains the reduced compiler and runtime. All three builds share the same source syntax.

The interactive test work/GustTest.cs checks saved undo and redo across two editor sessions and validates generated controls in the designer. Compile with the Windows .NET Framework 4.8 csc.exe and run from the repository root on an interactive desktop.
