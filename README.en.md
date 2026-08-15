# Audio2Mic

Audio2Mic is a minimal Windows 10/11 soundboard for VoiceMeeter Banana. It routes a local audio file to both your headphones and a virtual microphone, so teammates receive a clean digital signal instead of audio re-recorded through a physical microphone.

## Highlights

- F5 toggles dual playback to VoiceMeeter and the selected local output.
- F6/F7 move through the library and speak only the selected filename locally.
- F8 toggles local preview and remains available without VoiceMeeter.
- The list shows clip duration; software volume is adjusted in dB without changing microphone gain.
- A 100% microphone monitor helps compare perceived loudness manually.
- The first-run wizard asks only for a physical microphone and local output.

Audio2Mic never hides audio endpoints and never changes the default capture device without an unchecked opt-in followed by an explicit confirmation. It only enables the required B1 routes on VoiceMeeter Strip 0 and Strip 3; it does not overwrite A1, gains, mute states, or other buses.

Download VoiceMeeter only from the [official VB-Audio website](https://vb-audio.com/Voicemeeter/banana.htm). Put audio you have the right to use in the portable `audio` folder, run `app/Audio2Mic.exe`, and select `VoiceMeeter Out B1` as the input in your game.

No music, media sample, downloader, editor, or third-party installer is included. Release builds are self-contained for Windows x64 but are not commercially code-signed, so SmartScreen may warn on first launch.

See the [Chinese README](README.md) for full setup and build instructions.
