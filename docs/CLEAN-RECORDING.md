# Cleaning a recording

Audora can remove noise from the sound of a recording after it is made: a screen recording, a call you recorded, a voice
memo. It works on the sound only and writes a new WAV file. The original is never changed or replaced, and nothing leaves
your computer.

## How to use it

In Git Bash, in the project folder:

    AUDORA_DFN_DIR="path/to/folder/with/the/studio/files" dotnet run -c Release --project tools/Audora.Cli -- clean "path/to/recording.mp4"

The new file is saved next to the original as `recording-clean.wav`. Options:

- A second file name: `clean "recording.mp4" "result.wav"`.
- `--engine=standard` for the lighter RNNoise engine. The default is Studio (DeepFilterNet3), which needs
  `deepfilter.dll` and `DeepFilterNet3_onnx.tar.gz` in the folder named by `AUDORA_DFN_DIR`. Without them Standard is used.
- `--strength=85` to keep a little of the original sound, which can feel more natural. The default is 100.

## What it reads

The first audio track of any file Windows can open, such as MP4 and M4A (AAC), MP3, WAV and WMA. It does not read MKV or
FLV: in OBS, use File, Remux Recordings to make an MP4 first. Mono and stereo only. Stereo is cleaned one channel at a
time.

## What you get

A 16-bit, 48 kHz WAV file. The cleaning holds the sound back a little, and Audora takes that delay out again, so the new
sound is exactly as long as the old one and lines up with the picture.

## Putting it back into the video

Replace the audio track in any video editor. Or, if you have ffmpeg installed (it is not part of Audora):

    ffmpeg -i recording.mp4 -i recording-clean.wav -map 0:v -map 1:a -c:v copy -c:a aac recording-clean.mp4

## Speed and limits

Studio runs about 4 to 5 times faster than real time for each channel on the test computer, so a 10-minute stereo
recording takes roughly 4 minutes. Noise removal is made for voices: music and singing are treated as noise and can sound
dull or broken. For a recording with music, try `--strength=60` or leave it as it was.
