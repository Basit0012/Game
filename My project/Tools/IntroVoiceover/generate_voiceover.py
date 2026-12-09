"""Generate the opening-intro voiceover with the Gemini text-to-speech API.

Usage (from the project root):
    python -I Tools/IntroVoiceover/generate_voiceover.py                 # every line in lines.json
    python -I Tools/IntroVoiceover/generate_voiceover.py --only VO_03    # one line
    python -I Tools/IntroVoiceover/generate_voiceover.py --audition Charon,Orus --out <dir>

The API key is read from the GEMINI_API_KEY environment variable, falling back to the
Windows user-level variable (HKCU\\Environment) so a key set with `setx` works without a
restart. The key is never printed, logged or written anywhere.

Each line is written as a 24 kHz mono 16-bit WAV, then peak/loudness normalised in place so
every line sits at the same level (target RMS of speech frames, -1 dBFS peak ceiling).
"""

import argparse
import base64
import io
import json
import os
import sys
import time
import urllib.error
import urllib.request
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", ".."))
DEFAULT_OUT = os.path.join(PROJECT, "Assets", "Audio", "Intro", "Voiceover")
ENDPOINT = "https://generativelanguage.googleapis.com/v1beta/interactions"

TARGET_SPEECH_RMS_DBFS = -20.0
PEAK_CEILING_DBFS = -1.0


def read_api_key():
    key = os.environ.get("GEMINI_API_KEY", "").strip()
    if key:
        return key
    if sys.platform == "win32":
        try:
            import winreg

            with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as reg:
                value, _ = winreg.QueryValueEx(reg, "GEMINI_API_KEY")
                return str(value).strip()
        except OSError:
            pass
    return ""


def request_speech(key, model, voice, style, text, retries=4):
    body = {
        "model": model,
        "input": [
            {
                "type": "user_input",
                "content": [
                    {
                        "type": "text",
                        "text": text,
                        "annotations": [{"type": "speech_metadata", "style": style}],
                    }
                ],
            }
        ],
        "response_format": {"type": "audio", "mime_type": "audio/wav", "sample_rate": 24000},
        "generation_config": {"speech_config": [{"voice": voice}]},
    }
    data = json.dumps(body).encode("utf-8")
    for attempt in range(retries):
        req = urllib.request.Request(
            ENDPOINT,
            data=data,
            headers={"x-goog-api-key": key, "Content-Type": "application/json"},
            method="POST",
        )
        try:
            with urllib.request.urlopen(req, timeout=180) as resp:
                payload = json.loads(resp.read().decode("utf-8"))
            break
        except urllib.error.HTTPError as err:
            detail = err.read().decode("utf-8", "replace")[:600]
            if err.code in (429, 500, 503) and attempt < retries - 1:
                time.sleep(8 * (attempt + 1))
                continue
            raise RuntimeError(f"HTTP {err.code}: {detail}") from None

    audio_blocks = []
    for step in payload.get("steps", []):
        if step.get("type") != "model_output":
            continue
        for block in step.get("content", []):
            if block.get("type") == "audio" and block.get("data"):
                audio_blocks.append(block)
    if not audio_blocks:
        raise RuntimeError("No audio in response: " + json.dumps(payload)[:600])
    return base64.b64decode(audio_blocks[-1]["data"]), audio_blocks[-1].get("mime_type", "")


def decode_to_pcm(raw, mime):
    """Returns (int16 samples, sample_rate). Accepts a RIFF WAV or headerless L16 at 24 kHz."""
    if raw[:4] == b"RIFF":
        with wave.open(io.BytesIO(raw), "rb") as w:
            if w.getsampwidth() != 2:
                raise RuntimeError("Expected 16-bit audio, got %d bytes/sample" % w.getsampwidth())
            frames = w.readframes(w.getnframes())
            samples = np.frombuffer(frames, dtype="<i2")
            if w.getnchannels() > 1:
                samples = samples.reshape(-1, w.getnchannels()).mean(axis=1).astype("<i2")
            return samples, w.getframerate()
    return np.frombuffer(raw, dtype="<i2"), 24000


def normalise(samples, rate):
    x = samples.astype(np.float64) / 32768.0
    # Trim digital silence at the ends but keep a short natural tail.
    env = np.abs(x)
    above = np.where(env > 10 ** (-50 / 20))[0]
    if above.size:
        start = max(0, above[0] - int(0.06 * rate))
        end = min(len(x), above[-1] + int(0.25 * rate))
        x = x[start:end]
    # RMS over 20 ms frames that contain speech (above -45 dBFS).
    frame = int(0.02 * rate)
    n = len(x) // frame
    if n == 0:
        raise RuntimeError("Audio too short")
    frames = x[: n * frame].reshape(n, frame)
    frame_rms = np.sqrt((frames ** 2).mean(axis=1) + 1e-12)
    speech = frame_rms[frame_rms > 10 ** (-45 / 20)]
    if speech.size == 0:
        raise RuntimeError("No speech energy found")
    speech_rms = np.sqrt((speech ** 2).mean())
    gain = 10 ** (TARGET_SPEECH_RMS_DBFS / 20) / speech_rms
    peak = np.abs(x).max() * gain
    ceiling = 10 ** (PEAK_CEILING_DBFS / 20)
    if peak > ceiling:
        gain *= ceiling / peak
    # 8 ms fades so the clip never clicks.
    y = x * gain
    fade = int(0.008 * rate)
    ramp = np.linspace(0.0, 1.0, fade)
    y[:fade] *= ramp
    y[-fade:] *= ramp[::-1]
    return np.clip(np.round(y * 32767.0), -32768, 32767).astype("<i2")


def estimate_pitch_hz(samples, rate):
    """Median F0 from autocorrelation over voiced 40 ms frames (60-300 Hz)."""
    x = samples.astype(np.float64) / 32768.0
    frame = int(0.04 * rate)
    lo, hi = int(rate / 300), int(rate / 60)
    pitches = []
    for i in range(0, len(x) - frame, frame):
        f = x[i : i + frame]
        if np.sqrt((f ** 2).mean()) < 0.02:
            continue
        f = f - f.mean()
        ac = np.correlate(f, f, mode="full")[frame - 1 :]
        if ac[0] <= 0:
            continue
        lag = lo + int(np.argmax(ac[lo:hi]))
        if ac[lag] / ac[0] > 0.45:
            pitches.append(rate / lag)
    return float(np.median(pitches)) if pitches else 0.0


def write_wav(path, samples, rate):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes(samples.tobytes())


def validate(path):
    with wave.open(path, "rb") as w:
        ok = w.getnchannels() == 1 and w.getsampwidth() == 2 and w.getframerate() == 24000
        dur = w.getnframes() / float(w.getframerate())
        data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2")
    peak_db = 20 * np.log10(max(1, np.abs(data.astype(np.int32)).max()) / 32768.0)
    return ok and dur > 0.5, dur, peak_db


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--only", default="")
    parser.add_argument("--audition", default="")
    parser.add_argument("--out", default=DEFAULT_OUT)
    args = parser.parse_args()

    with open(os.path.join(HERE, "lines.json"), "r", encoding="utf-8") as fh:
        spec = json.load(fh)

    key = read_api_key()
    if not key:
        print("GEMINI_API_KEY is not set (process or Windows user environment).", file=sys.stderr)
        return 2

    model, style = spec["model"], spec["style"]
    if args.audition:
        text = spec["lines"][0]["text"]
        for voice in args.audition.split(","):
            raw, mime = request_speech(key, model, voice.strip(), style, text)
            pcm, rate = decode_to_pcm(raw, mime)
            out = os.path.join(args.out, f"audition_{voice.strip()}.wav")
            write_wav(out, normalise(pcm, rate), rate)
            print(f"{voice.strip():12s} pitch~{estimate_pitch_hz(pcm, rate):6.1f} Hz  {len(pcm) / rate:5.2f} s")
        return 0

    report = []
    for line in spec["lines"]:
        if args.only and line["id"] != args.only:
            continue
        raw, mime = request_speech(key, model, spec["voice"], style, line["text"])
        pcm, rate = decode_to_pcm(raw, mime)
        if rate != 24000:
            raise RuntimeError(f"{line['id']}: unexpected sample rate {rate}")
        out = os.path.join(args.out, line["id"] + ".wav")
        write_wav(out, normalise(pcm, rate), rate)
        ok, dur, peak = validate(out)
        report.append((line["id"], ok, dur, peak, estimate_pitch_hz(pcm, rate)))
        print(f"{line['id']}  valid={ok}  {dur:5.2f} s  peak {peak:5.1f} dBFS  pitch~{report[-1][4]:5.1f} Hz  ({mime or 'wav'})")
        time.sleep(1.0)
    return 0 if all(r[1] for r in report) else 1


if __name__ == "__main__":
    sys.exit(main())
