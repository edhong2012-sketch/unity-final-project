#!/usr/bin/env python3
"""Synthesizes the game's placeholder sound effects and ambience (T24).

Pure standard library: no downloads, no third-party audio. Output is 16-bit mono
22.05 kHz WAV under My project/Assets/_Project/Audio/. Run from the repository root:

    python3 tools/generate_audio.py

Every sound uses a fixed random seed, so rerunning produces identical files.
"""
import math
import os
import random
import struct
import wave

RATE = 22050
ROOT = os.path.join(os.path.dirname(__file__), "..", "My project", "Assets", "_Project", "Audio")


def write(folder, name, samples):
    path = os.path.join(ROOT, folder, name + ".wav")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    peak = max(1e-6, max(abs(s) for s in samples))
    scale = 0.89 / peak if peak > 0.89 else 1.0
    with wave.open(path, "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, s * scale)) * 32767)) for s in samples))


def noise(n, rng):
    return [rng.uniform(-1, 1) for _ in range(n)]


def lowpass(samples, amount):
    """One-pole low-pass; amount near 1 keeps more highs."""
    out, last = [], 0.0
    for s in samples:
        last += amount * (s - last)
        out.append(last)
    return out


def envelope(n, attack, decay):
    a = max(1, int(attack * RATE))
    return [i / a if i < a else math.exp(-(i - a) / (decay * RATE)) for i in range(n)]


def mix(*layers):
    n = max(len(layer) for layer in layers)
    return [sum(layer[i] for layer in layers if i < len(layer)) for i in range(n)]


def tone(freq, seconds, amp=1.0, decay=None, phase=0.0):
    n = int(seconds * RATE)
    return [amp * math.sin(2 * math.pi * freq * i / RATE + phase) * (math.exp(-i / (decay * RATE)) if decay else 1) for i in range(n)]


def footstep(seed, brightness, length, thump):
    rng = random.Random(seed)
    n = int(length * RATE)
    body = lowpass(noise(n, rng), brightness)
    env = envelope(n, 0.002, length / 4)
    low = tone(70 + rng.uniform(-10, 10), length, thump, decay=length / 5)
    return mix([b * e for b, e in zip(body, env)], low)


def gunshot(seed, crack, boom, tail, brightness):
    rng = random.Random(seed)
    n = int((0.05 + tail) * RATE)
    burst = lowpass(noise(n, rng), brightness)
    env = envelope(n, 0.0008, crack)
    tail_env = envelope(n, 0.01, tail / 3)
    body = [b * (e + 0.25 * t) for b, e, t in zip(burst, env, tail_env)]
    thump = tone(55, 0.05 + tail, boom, decay=0.06)
    return mix(body, thump)


def clicks(seed, times, brightness=0.6, length=0.35):
    rng = random.Random(seed)
    out = [0.0] * int(length * RATE)
    for t in times:
        start = int(t * RATE)
        click = lowpass(noise(400, rng), brightness)
        env = envelope(400, 0.0005, 0.004)
        for i, (c, e) in enumerate(zip(click, env)):
            if start + i < len(out):
                out[start + i] += c * e
    return out


def loop_fade(samples, fade=0.05):
    n = int(fade * RATE)
    for i in range(n):
        g = i / n
        samples[i] *= g
        samples[-1 - i] *= g
    return samples


def main():
    sfx, amb = "SFX/Generated", "Ambience/Generated"
    for i in range(3):
        write(sfx, f"step_tile_{i}", footstep(10 + i, 0.55, 0.09, 0.25))
        write(sfx, f"step_concrete_{i}", footstep(20 + i, 0.22, 0.12, 0.45))
        write(sfx, f"step_creature_{i}", footstep(30 + i, 0.15, 0.16, 0.6))
    write(sfx, "shot_pistol", gunshot(40, 0.012, 0.8, 0.45, 0.7))
    write(sfx, "shot_smg", gunshot(41, 0.010, 0.7, 0.35, 0.75))
    write(sfx, "shot_shotgun", gunshot(42, 0.02, 1.2, 0.7, 0.55))
    write(sfx, "shot_suppressed", gunshot(43, 0.006, 0.3, 0.12, 0.25))
    write(sfx, "shot_distant", [s * 0.6 for s in lowpass(gunshot(44, 0.03, 1.0, 1.2, 0.5), 0.08)])
    write(sfx, "reload", clicks(50, [0.02, 0.28, 0.55], 0.5, 0.75))
    write(sfx, "mag_check", clicks(51, [0.02, 0.1], 0.4, 0.2))
    write(sfx, "dry_fire", clicks(52, [0.0], 0.7, 0.08))
    rng = random.Random(60)
    write(sfx, "blast", mix([b * e for b, e in zip(lowpass(noise(int(1.8 * RATE), rng), 0.08), envelope(int(1.8 * RATE), 0.002, 0.5))],
                            tone(38, 1.8, 1.4, decay=0.35)))
    write(sfx, "flashbang", mix([b * e for b, e in zip(lowpass(noise(int(0.6 * RATE), rng), 0.9), envelope(int(0.6 * RATE), 0.0005, 0.05))],
                                tone(3800, 0.6, 0.3, decay=0.4)))
    write(sfx, "stalker_click", clicks(70, [0.0, 0.07, 0.13, 0.2, 0.3, 0.34], 0.85, 0.5))
    rng = random.Random(71)
    n = int(1.4 * RATE)
    breath = lowpass(noise(n, rng), 0.12)
    swell = [math.sin(math.pi * i / n) ** 2 for i in range(n)]
    write(sfx, "crawler_breath", [b * s * 1.5 for b, s in zip(breath, swell)])
    write(sfx, "creature_attack", mix(lowpass(noise(int(0.4 * RATE), random.Random(72)), 0.3), tone(180, 0.4, 0.6, decay=0.12)))
    write(sfx, "radio_blip", mix(tone(1400, 0.06, 0.5), [0] * int(0.09 * RATE) + tone(1800, 0.06, 0.5),
                                 [s * 0.08 for s in noise(int(0.2 * RATE), random.Random(80))]))
    write(sfx, "ui_click", clicks(81, [0.0], 0.3, 0.05))
    write(sfx, "hit_flesh", mix(lowpass(noise(int(0.12 * RATE), random.Random(82)), 0.2), tone(90, 0.12, 0.7, decay=0.04)))
    write(sfx, "tinnitus", loop_fade(tone(4400, 2.0, 0.25)))
    rng = random.Random(90)
    hum = mix(tone(60, 6.0, 0.35), tone(120, 6.0, 0.15), [s * 0.05 for s in lowpass(noise(int(6 * RATE), rng), 0.05)])
    write(amb, "amb_hospital", loop_fade(hum))
    pulse = [0.25 * math.sin(2 * math.pi * 100 * i / RATE) * (0.6 + 0.4 * math.sin(2 * math.pi * 0.5 * i / RATE)) for i in range(int(6 * RATE))]
    lab = mix(pulse, tone(220, 6.0, 0.05), [s * 0.04 for s in lowpass(noise(int(6 * RATE), rng), 0.3)])
    write(amb, "amb_lab", loop_fade(lab))
    wind = [s * (0.5 + 0.5 * math.sin(2 * math.pi * 0.25 * i / RATE)) for i, s in enumerate(lowpass(noise(int(8 * RATE), rng), 0.03))]
    write(amb, "amb_outside", loop_fade([s * 2.5 for s in wind]))
    print("Wrote sounds to", os.path.normpath(ROOT))


if __name__ == "__main__":
    main()
