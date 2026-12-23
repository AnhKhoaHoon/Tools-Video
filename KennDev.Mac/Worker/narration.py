"""Synthesize each cue separately and lay it on a sample-accurate mono track."""
import subprocess
import wave

import intelligence
from review_store import key, staging

RATE = 24000


def audio_length(path):
    result = subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration",
                             "-of", "csv=p=0", path], text=True, capture_output=True, check=True)
    return float(result.stdout)


def fit_voice(path, available, mood="tự nhiên"):
    duration = audio_length(path)
    # Leave a small margin for the last analysis window of the tempo filter.
    speed = max(1, duration / (available / RATE * .975))
    filters = []
    pitch = {"vui": 1.06, "hồi hộp": 1.025, "buồn": .95, "bí ẩn": .94, "quyết liệt": 1.035}.get(mood)
    if pitch:
        filters.extend([f"aresample={RATE}", f"asetrate={round(RATE*pitch)}",
                        f"aresample={RATE}", f"atempo={1/pitch:.6f}"])
    while speed > 2:
        filters.append("atempo=2")
        speed /= 2
    if speed > 1:
        filters.append(f"atempo={speed:.6f}")
    result = subprocess.run(["ffmpeg", "-nostdin", "-v", "error", "-i", path, "-vn",
                             "-af", ",".join(filters) or "anull", "-ar", str(RATE), "-ac", "1",
                             "-f", "s16le", "pipe:1"], capture_output=True)
    if result.returncode or not result.stdout:
        raise RuntimeError(f"Không đọc được âm thanh {path.name}.")
    return result.stdout[:available * 2]


RATES = {"hồi hộp": 5, "vui": 8, "buồn": -13, "quyết liệt": 12, "bí ẩn": -9}


def delivery(cue, req):
    mood = cue.get("emotion", "tự nhiên") if req.get("expressive") else "tự nhiên"
    rate = max(-50, min(50, req["rate"] + RATES.get(mood, 0)))
    return rate, mood


def render(cues, duration, req, cache, output, send):
    if not cues:
        raise ValueError("Chưa có lời đọc. Chọn tệp SRT, dùng Gemini hoặc tắt lồng tiếng.")
    with wave.open(str(output), "wb") as track:
        track.setparams((1, 2, RATE, 0, "NONE", ""))
        for i, cue in enumerate(cues, 1):
            start, end = [round(cue[t] * RATE) for t in ("start", "end")]
            voice = req.get("cast", {}).get(cue.get("role"), req["voice"])
            rate, mood = delivery(cue, req)
            style = req.get("style", "Kể chuyện") + ", " + mood if voice.startswith(("gemini:", "openai:")) else None
            path = cache / f"{key(voice, rate, cue['text'], style)}.mp3"
            send(status=f"Lồng tiếng · {i}/{len(cues)} · {voice}")
            if not path.is_file():
                with staging(path) as partial:
                    intelligence.speak(cue["text"], partial, dict(req, voice=voice, rate=rate, style=style), send)
            if start < track.tell() or end <= start:
                raise ValueError(f"Kiểm tra thời gian câu {i}.")
            track.writeframesraw(b"\0\0" * (start - track.tell()))
            track.writeframesraw(fit_voice(path, end - start, mood if voice.startswith("mac:") else "tự nhiên"))
        track.writeframesraw(b"\0\0" * max(0, round(duration * RATE) - track.tell()))
