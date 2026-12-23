"""A cut list and its subtitle cues share the same output clock (seconds)."""
import math
import re


def parse_srt(text, duration, *, strict=False):
    def seconds(value):
        match = re.fullmatch(r"(\d+):([0-5]\d):([0-5]\d)[,.](\d{3})", value)
        if not match:
            raise ValueError(f"Mốc phụ đề không hợp lệ: {value[:50]}")
        h, m, s, ms = map(int, match.groups())
        return h * 3600 + m * 60 + s + ms / 1000

    cues = []
    for index, block in enumerate(re.split(r"\n[ \t]*\n+", text.replace("\r", "").strip("\ufeff \n")), 1):
        rows = block.strip().splitlines()
        if rows and rows[0].strip().isdigit():
            rows.pop(0)
        if len(rows) < 2 or rows[0].count("-->") != 1:
            raise ValueError(f"Kiểm tra cấu trúc SRT ở câu {index}.")
        start, end = (seconds(x.strip()) for x in rows[0].split("-->"))
        line = " ".join(" ".join(rows[1:]).split())
        if end <= start or not line or (strict and (end > duration + .001 or
                (cues and start < cues[-1]["end"]))):
            raise ValueError(f"Câu {index} bị trống, chồng thời gian hoặc vượt thời lượng phim.")
        if start < duration:
            cues.append({"start": start, "end": min(end, duration), "text": line})
    if not cues:
        raise ValueError("Không có câu phụ đề trong thời lượng video.")
    return sorted(cues, key=lambda x: x["start"])


def sample(source, duration, send):
    """Decode sequentially, keeping only a motion score and a small fingerprint twice a second."""
    import cv2
    import numpy as np
    video = cv2.VideoCapture(str(source))
    fps = video.get(cv2.CAP_PROP_FPS)
    if not video.isOpened() or not math.isfinite(fps) or fps <= 0:
        video.release()
        raise ValueError("Không thể phân tích hình ảnh phim.")
    samples, last = [], None
    frame = 0
    try:
        while video.grab():
            frame += 1
            if (frame - 1) / fps < len(samples) / 2:
                continue
            ok, image = video.retrieve()
            if not ok:
                continue
            gray = cv2.cvtColor(cv2.resize(image, (160, 90)), cv2.COLOR_BGR2GRAY)
            diff = cv2.mean(cv2.absdiff(gray, last))[0] if last is not None else 0
            last = gray
            small = cv2.resize(gray, (9, 8))
            signature = int.from_bytes(np.packbits(small[:, 1:] > small[:, :-1]).tobytes(), "big")
            samples.append([round(diff, 2), signature, round(gray.std(), 1)])
            if len(samples) % 60 == 1:
                send(status=f"Phân tích cảnh · {min(100, len(samples) * 50 / duration):.0f}%")
    finally:
        video.release()
    if not samples:
        raise ValueError("Không đọc được khung hình.")
    return samples


def storyboard(duration, target, samples, transcript):
    """Reserve chronological slots throughout the film, then rank distinct shots per slot."""
    budget = round(min(target, duration), 3)
    if budget <= 0:
        raise ValueError("Thời lượng phải lớn hơn 0.")
    count = max(1, math.ceil(budget / 10))
    slots, used, dialogue_seen = [], [], set()
    for index in range(count):
        left, right = duration * index / count, duration * (index + 1) / count
        start, end = round(budget * index / count, 3), round(budget * (index + 1) / count, 3)
        length = end - start
        nearby = [c for c in transcript if c["end"] > left and c["start"] < right]
        starts = {left, right - length, (left + right - length) / 2}
        starts.update(c["start"] for c in nearby)
        starts.update(i / 2 for i in range(int(left * 2), min(len(samples), math.ceil(right * 2)))
                      if samples[i][0] >= 32 or i % 8 == 0)
        ranked = []
        for pos in sorted({round(max(left, min(right - length, t)), 3) for t in starts}):
            limit = round(pos + length, 3)
            frames = samples[round(pos * 2):round(limit * 2)] or samples[-1:]
            motion = sum(min(35, x[0]) for x in frames) / len(frames)
            _, signature, contrast = frames[len(frames) // 2]
            cuts = sum(x[0] >= 32 for x in frames)
            talk = [c for c in nearby if pos <= (c["start"] + c["end"]) / 2 < limit]
            words = " ".join(c["text"] for c in talk)
            split = sum(c["start"] < pos < c["end"] or c["start"] < limit < c["end"] for c in nearby)
            dialogue = words.casefold()
            repeats_shot = any((signature ^ prior).bit_count() < 6 for prior in used)
            repeats_dialogue = dialogue in dialogue_seen
            score = (motion + min(12, len(words) / 6) + min(3, cuts) * 2 - split * 4
                     + min(8, contrast / 6))
            score -= 28 * repeats_shot + 22 * repeats_dialogue + 15 * (contrast < 9)
            ranked.append((score, pos, signature, words))
        picks, choice_signatures = [], []
        for score, pos, signature, words in sorted(ranked, key=lambda r: -r[0]):
            if any(abs(item["source"] - pos) < length * .55 for item in picks):
                continue
            if any((signature ^ prior).bit_count() < 5 for prior in choice_signatures):
                continue
            if not picks:
                used.append(signature)
                if words:
                    dialogue_seen.add(words.casefold())
            choice_signatures.append(signature)
            picks.append({"source": pos, "text": words, "score": round(score, 2)})
            if len(picks) == 3:
                break
        slots.append({"start": start, "end": end, "choices": picks})
    return slots


def sequence(slots, lines=None, edits=None):
    if lines is not None and len(lines) != len(slots):
        raise ValueError(f"AI trả về {len(lines)}/{len(slots)} đoạn. Kiểm tra kết quả trước khi gửi lại.")
    timeline, cues = [], []
    for i, slot in enumerate(slots):
        row = lines[i] if lines is not None else None
        if lines is not None and (not isinstance(row, dict) or "choice" not in row):
            raise ValueError(f"Thiếu lựa chọn cảnh {i+1}.")
        choice = (edits or {}).get(str(i), row["choice"] if row else 0)
        if type(choice) is not int or choice not in range(len(slot["choices"])):
            raise ValueError(f"Lựa chọn cảnh {i+1} không hợp lệ.")
        pick = slot["choices"][choice]
        cut = {"start": slot["start"], "end": slot["end"], "source": pick["source"], "score": pick["score"]}
        cut["choice"] = choice
        timeline.append(cut)
        if row:
            if row.get("role") not in ("nam", "nữ", "dẫn") or not isinstance(row.get("text"), str) or not row["text"].strip():
                raise ValueError(f"Lời đọc hoặc vai không hợp lệ ở câu {i+1}.")
            cues.append({"start": cut["start"], "end": cut["end"], "role": row["role"],
                         "text": " ".join(row["text"].split()),
                         **{k: row[k] for k in ("speaker", "emotion") if k in row}})
    return timeline, cues


def remap(timeline, transcript):
    cues = []
    # Adjacent shots from the same stretch of film need no cut in the middle of a sentence.
    spans = []
    for cut in timeline:
        if spans and abs(spans[-1]["source"] + spans[-1]["end"] - spans[-1]["start"] - cut["source"]) < .001:
            spans[-1]["end"] = cut["end"]
        else:
            spans.append(cut.copy())
    for cut in spans:
        delta = cut["start"] - cut["source"]
        for row in transcript:
            middle = (row["start"] + row["end"])/2 + delta
            if cut["start"] <= middle < cut["end"]:
                start = max(cut["start"], row["start"] + delta, cues[-1]["end"] if cues else 0)
                end = min(cut["end"], row["end"] + delta)
                if end - start >= .08:
                    cues.append({"start": round(start, 3), "end": round(end, 3), "text": row["text"]})
    return cues


def cast(cues, original):
    roles = {(x["start"], x["end"]): x for x in original}
    for cue in cues:
        meta = roles.get((cue["start"], cue["end"]), {})
        role = meta.get("role", "dẫn")
        for field in ("speaker", "emotion"):
            if field in meta:
                cue[field] = meta[field]
        match = re.match(r"^\[(nam|nữ|dẫn)\]\s*", cue["text"], re.I)
        if match:
            role, cue["text"] = match[1].lower(), cue["text"][match.end():].strip()
            if not cue["text"]:
                raise ValueError("Thiếu lời đọc sau tên vai.")
        cue["role"] = role
    return cues
