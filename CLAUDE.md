# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

An interactive, menu-driven Windows console app ("Double Shot Audio Multi Tool") that wraps `ffmpeg` for audio/video post-production chores: making videos frame-scrubbable in Cubase/Nuendo, extracting 24-bit WAV, replacing a video's audio (MOV+PCM or MP4+AAC), and WAV to MP3. It is Windows-only and requires `ffmpeg` to be on `PATH`. A planned feature (per README) is an ambisonic audio-to-video embedder.

## Building

There is no `.sln`, no CMake, no tests and no linter in the repo. The only build definition is `DSA-Multitool.vcxproj` (MSVC, toolset v142 / Visual Studio 2019, Console subsystem, Unicode charset, Debug/Release for Win32 and x64).

- Visual Studio: open `DSA-Multitool.vcxproj` and build (F5 to debug, Ctrl+F5 to run).
- Command line (Developer Command Prompt): `msbuild DSA-Multitool.vcxproj /p:Configuration=Release /p:Platform=x64`
- Only `Debug|Win32` sets `/std:c++17`; other configurations use the compiler default.

The code uses MSVC-only CRT calls (`_dupenv_s`, `errno_t`) and `system("pause")`, so it will not build with GCC/Clang on Linux as-is. It cannot be built or run in a Linux container.

## Architecture

Two translation units:

- `Multitool-Main.cpp`: `main()` loop. Each iteration calls `CheckFfmpeg()`, which reads `PATH` and does a case-insensitive substring search for `"ffmpeg"` (it does not actually invoke ffmpeg). Then it prints the ASCII banner and menu, reads a number, and dispatches to an action. After an action finishes, the loop returns to the menu.
- `Multitool-Actions.cpp`: one function per menu item. Each prompts for drag-and-dropped file path(s) with `std::getline`, builds an ffmpeg command string, and runs it with `system()`.

Adding a tool means: write the action function in `Multitool-Actions.cpp`, declare it in `Multitool-Actions.h`, add the menu line and `case` in `main()`, and update the Features list in `README.md`.

### Non-obvious behavior to preserve or be careful with

- **Input paths are expected to be wrapped in double quotes**, as Windows Explorer produces when dragging a file into the console. Validation checks that the first character is `"`. Output names are built by string surgery that relies on this: `sResultFile` inserts a suffix at `length() - 5` and `sResultFileNewFormat` erases the last 5 characters, i.e. it assumes a 3-letter extension plus the closing quote (`.mp4"`). The `sAppend` values for new-format outputs therefore include their own closing `"` (e.g. `"-WavAudio.wav\""`). Paths with 4-letter extensions or no quotes produce wrong output names.
- **`Multitool-Actions.h` does not match `Multitool-Actions.cpp`**: the header declares `sResultFile`/`sResultFileNewFormat` as `extern std::string`, but the `.cpp` defines them as functions in `namespace GlobalVariable`. It links only because the `.cpp` does not include its own header and `main` never touches those symbols. Including the header in the `.cpp` (or using these from `main`) will break the build until the header is fixed. The header's `#endif` also has a stray trailing token.
- `CombineVideoAudioAac()` shadows the globals with locals and skips input validation, unlike the other actions.
- In `CombineVideoAudioWav()`, the retry loop for the audio path reads into `sVideoFile` instead of `sAudioFile`.
- In `main()`, `case 6` (Quit) falls through to `default` and prints "This is not a valid option!" before exiting; the menu accepts 1 to 100.

### ffmpeg commands used

| Menu | Flags | Output suffix |
|---|---|---|
| 1 Video for Nuendo/Cubase | `-bf 0 -g 1` (no B-frames, every frame a keyframe; README notes this is meant to avoid changing codec/resolution) | `-Nuendo` before original extension |
| 2 Audio extract | `-vn -c:a pcm_s24le` | `-WavAudio.wav` |
| 3 Replace audio, MOV | `-map 0:v:0 -map 1:a:0 -c:v copy -c:a copy` (audio must be WAV) | `-NewAudio.mov` |
| 4 Replace audio, MP4 | `-map 0:v:0 -map 1:a:0 -c:v copy -c:a aac` | `-NewAudio.mp4` |
| 5 WAV to MP3 | `-c:a libmp3lame -q:a 2` | `.mp3` |
