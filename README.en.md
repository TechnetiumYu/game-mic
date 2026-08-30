# Audio2Mic

Audio2Mic is a minimal Windows 10/11 soundboard for VoiceMeeter Banana. It routes a local audio file to both your headphones and a virtual microphone, so teammates receive a clean digital signal instead of audio re-recorded through a physical microphone.

## Highlights

- Up Arrow toggles dual playback to VoiceMeeter and the selected local output.
- Left/Right Arrow move through the library and speak only the selected filename locally.
- Down Arrow toggles local preview and remains available without VoiceMeeter.
- A non-blocking low-level keyboard hook keeps the arrows available in fullscreen games while still passing every key to the game.
- The list shows clip duration; software volume is adjusted in dB without changing microphone gain.
- A 100% microphone monitor helps compare perceived loudness manually.
- The first-run wizard asks only for a physical microphone and local output.
- The app lives in the notification area instead of the taskbar. Closing or minimizing hides it; the tray menu can explicitly enable per-user startup.

Audio2Mic directly relays the user-selected physical microphone into `VoiceMeeter Input`, so the real microphone remains present even when VoiceMeeter A1 is empty. It never hides audio endpoints and never changes the default capture device without an unchecked opt-in followed by an explicit confirmation. It only enables `Strip[3].B1`; it does not overwrite hardware inputs, A1, gains, mute states, or other buses.

The window close button only hides Audio2Mic. Choose “Exit (and close VoiceMeeter)” from the tray menu to stop both programs. Startup is disabled by default and is changed only when the user toggles the tray option.

Download VoiceMeeter only from the [official VB-Audio website](https://vb-audio.com/Voicemeeter/banana.htm). Put audio you have the right to use in the portable `audio` folder, run `app/Audio2Mic.exe`, and select `VoiceMeeter Out B1` as the input in your game.

No music, media sample, downloader, editor, or third-party installer is included. Release builds are self-contained for Windows x64 but are not commercially code-signed, so SmartScreen may warn on first launch.

See the [Chinese README](README.md) for full setup and build instructions.
