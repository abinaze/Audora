# Cleaning a recording

> **At a glance.** Audora can remove noise from the sound of a recording after it is made: a screen recording, a call you recorded, a voice memo. It writes a new WAV file. The original is never changed, and nothing leaves your computer.

## Clean a recording

In Git Bash, in the project folder:

    AUDORA_DFN_DIR="path/to/folder/with/the/studio/files" dotnet run -c Release --project tools/Audora.Cli -- clean "path/to/recording.mp4"

The new file is saved next to the original as `recording-clean.wav`.

| Option | What it does |
| --- | --- |
| A second file name, for example `clean "recording.mp4" "result.wav"` | Saves the result under that name |
| `--engine=standard` | Uses the lighter RNNoise engine. The default is Studio (DeepFilterNet3) |
| `--strength=85` | Keeps a little of the original sound, which can feel more natural. The default is 100 |

Studio needs `deepfilter.dll` and `DeepFilterNet3_onnx.tar.gz` in the folder named by `AUDORA_DFN_DIR`. Without them, Standard is used.

## What it reads and what you get

| | |
| --- | --- |
| Reads | The first audio track of any file Windows can open: MP4 and M4A (AAC), MP3, WAV, WMA |
| Does not read | MKV and FLV. In OBS, use File, Remux Recordings to make an MP4 first |
| Channels | Mono and stereo. Stereo is cleaned one channel at a time |
| Gives | A 16-bit, 48 kHz WAV file |

The cleaning holds the sound back a little, and Audora takes that delay out again. The new sound is exactly as long as the old one and lines up with the picture.

## Put it back into the video

Replace the audio track in any video editor. Or, if you have ffmpeg installed (it is not part of Audora):

    ffmpeg -i recording.mp4 -i recording-clean.wav -map 0:v -map 1:a -c:v copy -c:a aac recording-clean.mp4

## Speed and limits

- Studio runs about 4 to 5 times faster than real time for each channel on the test computer. A 10-minute stereo recording takes roughly 4 minutes.
- Noise removal is made for voices. Music and singing are treated as noise and can sound dull or broken. For a recording with music, try `--strength=60`, or leave it as it was.
- See [Noise removal](NOISE.md) for what the engines are and how well they work.
