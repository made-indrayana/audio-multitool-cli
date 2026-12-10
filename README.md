# Indra's Audio Multitool for Command Line Interface

Multitool is a ffmpeg-wrapper developed for a few video-audio related workflow.
At this moment this is a Windows-Only application.

***You have to have ffmpeg installed and configured to be used as a command in the command line to make this program to work.***
FFMpeg Download and setup in Windows: [Link](https://video.stackexchange.com/questions/20495/how-do-i-set-up-and-use-ffmpeg-in-windows)

## Features
1. Video converter for Cubase / Nuendo to accomodate frame-per-frame scrubbing
   * Does not change the original codec nor the resolution thus avoiding re-encoding
   * Sets B Frames number to zero and makes every frame as a keyframe with `-bf 0` and `-g 1`
2. Audio Extractor
   * Extracts audio out of a video file in WAV 24 bit format
3. Audio Replacer for Video (MOV container with WAV)
   * Replaces audio in the video with PCM 24bit codec quality regardless of source audio file
   * Changes the video container to MOV to accomodate PCM codec
4. Audio Replacer for Video (MP4 container with AAC)
   * Replaces audio in the video with AAC codec regardless of source audio file
   * Use MP4 video container
5. WAV to MP3 converter (VBR 192k Quality)

## Planned Feature
1. Ambisonic Audio to Video embedder

## New cross-platform version (in progress)

A C# (.NET 10) rewrite lives in `src/` and `tests/`, as the first step towards a self-contained, cross-platform app with a drag-and-drop GUI and bundled ffmpeg.

- `src/AudioMultitool.Core`: the five jobs (same ffmpeg arguments as the menu above, except job 1, which now encodes all-intra H.264 with `-c:v libx264 -preset veryfast -g 1 -bf 0 -crf 18 -c:a copy`), output naming, ffmpeg discovery (bundled copy first, then PATH), progress parsing and a batch runner.
- `src/AudioMultitool.App`: the Avalonia desktop app (Windows, macOS, Linux). Pick a job, drop files or folders (or use Browse), press Start. Every file in the queue gets the same job. For the replace-audio jobs, drop videos and audio together: files with the same name are paired.
- `tests/AudioMultitool.Core.Tests`: unit tests, plus integration tests that run real ffmpeg when it is installed.
- `tests/AudioMultitool.App.Tests`: view-model tests and headless UI tests.

With the .NET 10 SDK:

- Run the app: `dotnet run --project src/AudioMultitool.App`
- Run the tests: `dotnet test --solution AudioMultitool.slnx`

The app looks for ffmpeg in an `ffmpeg` folder next to it, then next to it directly, then on PATH. Bundling ffmpeg comes in a later phase.
