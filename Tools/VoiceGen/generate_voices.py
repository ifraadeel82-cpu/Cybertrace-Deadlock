"""
CYBERTRACE: DEADLOCK - AI voice generator (offline, free).

Reads every dialogue line from Assets/Scripts/Editor/StoryDataCreator.cs, speaks it with
Piper TTS (voice en_US-libritts_r-medium, one speaker per character from voices.json) and
writes Assets/Audio/Voice/VO_<speaker>_<hash>.ogg.

The <hash> is FNV-1a of "speaker\ntext", the same hash VoiceLinker.cs uses in Unity, so
CYBERTRACE > Link Voice Lines finds the right clip for every line automatically.

Needs:  pip install piper-tts numpy   and ffmpeg on PATH.
Voice:  en_US-libritts_r-medium.onnx + .onnx.json from huggingface.co/rhasspy/piper-voices
Run:    python Tools/VoiceGen/generate_voices.py --model path/to/en_US-libritts_r-medium.onnx
Only missing files are made; add --force to remake all (e.g. after changing voices.json).
"""
import argparse, json, os, re, subprocess, sys, tempfile, wave
import warnings
warnings.filterwarnings("ignore")

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SOURCE = os.path.join(ROOT, "Assets", "Scripts", "Editor", "StoryDataCreator.cs")
OUT = os.path.join(ROOT, "Assets", "Audio", "Voice")
LIT = r'"(?:[^"\\]|\\.)*"'

# Spoken form only (the subtitle text is unchanged).
SAY = [
    (r"\bADMIN-ECOLE\b", "admin E Cole"), (r"\bE\. Cole\b", "E Cole"), (r"\b22:58\b", "twenty-two fifty-eight"),
    (r"\bIT is\b", "I.T. is"), (r"\bDEADLOCK\b", "Deadlock"), (r"\bNEXUS\b", "Nexus"), (r"\bDr\.", "Doctor"),
    (r"\bAI\b", "A.I."), (r"^\s*\.\.\.\s*", ""), (r'"', ""),
]


def unescape(s):
    s = s[1:-1]
    table = {"n": "\n", "t": "\t", '"': '"', "\\": "\\"}
    return re.sub(r"\\u([0-9a-fA-F]{4})|\\(.)",
                  lambda m: chr(int(m.group(1), 16)) if m.group(1) else table.get(m.group(2), m.group(2)), s)


def read_lines():
    src = open(SOURCE, encoding="utf-8").read()
    result = []
    for m in re.finditer(r'Dialogue\(\s*(' + LIT + r')\s*,(.*?)\);\s*\n', src, re.S):
        for t in re.finditer(r'\(\s*(' + LIT + r')\s*,\s*((?:' + LIT + r'\s*\+?\s*)+)\)', m.group(2)):
            speaker = unescape(t.group(1))
            text = "".join(unescape(x) for x in re.findall(LIT, t.group(2)))
            result.append((unescape(m.group(1)), speaker, text))
    return result


def key_hash(speaker, text):
    """FNV-1a 32-bit, identical to VoiceLinker.Hash in Unity."""
    key = speaker.strip() + "\n" + text.replace("\r\n", "\n").strip()
    h = 0x811C9DC5
    for b in key.encode("utf-8"):
        h = ((h ^ b) * 0x01000193) & 0xFFFFFFFF
    return "%08x" % h


def slug(speaker):
    return re.sub(r"[^A-Za-z0-9]+", "", speaker.title())


def spoken(text):
    for pattern, repl in SAY:
        text = re.sub(pattern, repl, text)
    return text.replace("\n", " ").strip()


# Lines that need a softer, slower, more emotional delivery (per dialogue asset).
EMOTIONAL = {
    "DLG_Epilogue_Farewell": {"length_scale": 1.25, "noise_scale": 0.75, "noise_w_scale": 1.0, "sentence_silence": 0.45,
                              "chain": "highpass=f=80,equalizer=f=3500:t=q:w=1:g=-3,aecho=0.8:0.6:45|70:0.10|0.06,",
                              "loudness": -18},
}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--model", required=True)
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()

    from piper import PiperVoice, SynthesisConfig
    voice = PiperVoice.load(args.model)
    cast = json.load(open(os.path.join(os.path.dirname(__file__), "voices.json"), encoding="utf-8"))
    os.makedirs(OUT, exist_ok=True)

    made = skipped = 0
    for dialogue, speaker, text in read_lines():
        say = spoken(text)
        if not re.search(r"[A-Za-z]", say):
            continue  # silent beat such as "..."
        if speaker not in cast:
            print("No voice for speaker:", speaker); continue
        path = os.path.join(OUT, "VO_%s_%s.ogg" % (slug(speaker), key_hash(speaker, text)))
        if os.path.exists(path) and not args.force:
            skipped += 1; continue
        c = cast[speaker]
        emo = EMOTIONAL.get(dialogue)
        if emo:
            cfg = SynthesisConfig(speaker_id=c["speaker"], length_scale=c.get("speed", 1.0) * emo["length_scale"],
                                  noise_scale=emo["noise_scale"], noise_w_scale=emo["noise_w_scale"],
                                  sentence_silence=emo["sentence_silence"])
        else:
            cfg = SynthesisConfig(speaker_id=c["speaker"], length_scale=c.get("speed", 1.0))
        with tempfile.TemporaryDirectory() as tmp:
            wav = os.path.join(tmp, "line.wav")
            with wave.open(wav, "wb") as w:
                voice.synthesize_wav(say, w, syn_config=cfg)
            chain = emo["chain"] if emo else "highpass=f=80,"
            if c.get("radio"):
                chain += "highpass=f=350,lowpass=f=3200,acrusher=bits=10:mix=0.25,"
            chain += "adelay=60,apad=pad_dur=0.25,loudnorm=I=%d:TP=-1.5:LRA=7" % (emo["loudness"] if emo else -16)
            subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-i", wav, "-af", chain,
                            "-ar", "44100", "-ac", "1", "-c:a", "libvorbis", "-q:a", "5", path], check=True)
        made += 1
        print("made", os.path.basename(path), "|", dialogue, "|", speaker)
    print("Done: %d made, %d already there." % (made, skipped))


if __name__ == "__main__":
    main()
