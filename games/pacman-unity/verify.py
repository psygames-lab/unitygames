"""Exercise a -reefSmoke player. --obs records only the visible QA game window."""
import argparse
from array import array
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parent
parser = argparse.ArgumentParser()
parser.add_argument("--obs", action="store_true", help="Also record video-only and combined runs with OBS")
args = parser.parse_args()
player = root / "Build/QA/PearlDrift.exe"
check = root.parents[2] / "psyspec/check.py"
rules = root / "telemetry/marker_config.json"


def verify_video(folder, events):
    receipt = json.loads((folder / "bridge.json").read_text(encoding="utf8"))["obs"]
    assert not receipt["paused"] and not receipt["scene_changed"]
    video = folder / receipt["video"]
    assert video.stem == folder.name + "_gameplay" and video.parent == folder
    probe = json.loads(subprocess.check_output(["ffprobe", "-v", "error", "-show_entries",
                       "format=duration:stream=codec_type,width,height", "-of", "json", video]))
    assert {"audio", "video"} <= {s["codec_type"] for s in probe["streams"]}
    anchors = [r["timestamp_usec"] for r in events if r["event_tag"] == "sync_pulse"]
    duration = float(probe["format"]["duration"])
    span = (anchors[-1] - anchors[0]) / 1e6
    assert span - .2 <= duration <= span + 5, (duration, span)
    decode = ["ffmpeg", "-v", "error", "-i", video]
    audio = array("h", subprocess.check_output(decode + ["-vn", "-ac", "1", "-ar", "16000", "-f", "s16le", "-"]))
    peak = max(map(abs, audio), default=0)
    assert peak > 100, "Silent audio"
    raw = subprocess.check_output(decode + ["-an", "-vf", "fps=5,scale=80:45,format=gray", "-f", "rawvideo", "-"])
    frames = [raw[i:i+3600] for i in range(0, len(raw), 3600)]
    assert len(set(frames)) > 10 and max(raw) > 150, "Blank or frozen game"
    print("OBS", video.name, "seconds", duration, "pulse interval", span, "audio peak", peak)


def run(mode):
    out = Path(tempfile.mkdtemp(prefix=mode+"-", dir=root / "Build"))
    print(mode, out, flush=True)
    log = out / "player.log"
    subprocess.run([player, "-screen-width", "1280", "-screen-height", "720", "-screen-fullscreen", "0",
                    "-logFile", log], cwd=player.parent, timeout=105, check=True,
                   env=dict(os.environ, REEF_OUTPUT=str(out), REEF_BRIDGE=mode, REEF_FILM="0"))
    text = log.read_text(encoding="utf8", errors="replace")
    assert "Exception:" not in text, text[-1500:]
    folder = Path((out / "session.txt").read_text(encoding="utf8"))
    assert folder.parent == out
    manifest = json.loads(next(folder.glob("*manifest.json")).read_text(encoding="utf8"))
    assert manifest["participant_label"] == "QA"
    command = [sys.executable, check, folder, "--rules", rules]
    if mode == "mock-abort":
        assert not manifest["recording"]["complete"] and manifest["transport"]["status"] == "interrupted"
        result = subprocess.run(command, capture_output=True, text=True)
        assert result.returncode == 1 and "Incomplete recording" in result.stderr
        print("OK interrupted")
        return
    assert "REEF_SMOKE_OK" in text and (out / "replay.png").is_file(), text[-1500:]
    report = json.loads(subprocess.check_output(command))
    rows = [json.loads(line) for line in next(folder.glob("*events.jsonl")).read_text(encoding="utf8").splitlines()]
    assert sum(r["event_tag"] == "response" for r in rows) == 4
    if mode == "local":
        assert "driver" not in report and not (folder / "bridge.json").exists()
    else:
        assert report["clock_pairs"] >= 3, report
        assert report["driver"] == ("mock" if "mock" in mode else "none")
        assert report["codes"] == ([241, 10, 23, 11, 12, 41, 242] if "mock" in mode else []), report
        assert manifest["metadata"]["equipment"]["record"] == ("obs" in mode)
        if "obs" in mode:
            verify_video(folder, rows)
    if "obs" not in mode:
        assert not list(folder.glob("*_gameplay.*"))
    print("OK", report, flush=True)


for test in ["local", "mock", "mock-abort"] + (["obs", "mock-obs"] if args.obs else []):
    run(test)
