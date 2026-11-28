"""
Runs every experiment condition with the same seeds using the standalone build (headless, fixed 60 frames
per game second, so runs are repeatable) and merges the logs into docs/week10/data/runs.csv.

  python tools/run_experiments.py            (build first: menu Pong ANN / 2. Windows Build Al)
"""
import csv
import subprocess
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

EXE = Path("Builds/PongANN/PongANN.exe")
OUT = Path("docs/week10/data")
RAW = OUT / "raw"
SEEDS = range(1, 11)
DURATION, INTERVAL = 600, 30

CONDITIONS = {
    "static":        ("Kontrol: raket hareketsiz", ["-static", "1"]),
    "lr0.11":        ("Öğrenme hızı 0.11 (ders)", ["-lr", "0.11"]),
    "lr0.001":       ("Öğrenme hızı 0.001", ["-lr", "0.001"]),
    "lr0.11_bounce": ("0.11 + sekme ışını", ["-lr", "0.11", "-bounce", "1"]),
    "lr0.001_bounce": ("0.001 + sekme ışını", ["-lr", "0.001", "-bounce", "1"]),
    "lr0.11_tanhd":  ("0.11 + tanh türevi", ["-lr", "0.11", "-tanhDerivative", "1"]),
    # learned or only tracking? train 5 minutes, then freeze the weights for 5 minutes
    "lr0.11_freeze":        ("0.11, 5. dk'da donduruldu", ["-lr", "0.11", "-freezeAfter", "300"]),
    "lr0.11_bounce_freeze": ("0.11 + sekme, 5. dk'da donduruldu", ["-lr", "0.11", "-bounce", "1", "-freezeAfter", "300"]),
    "lr0.001_freeze":       ("0.001, 5. dk'da donduruldu", ["-lr", "0.001", "-freezeAfter", "300"]),
}


def run(job):
    cond, seed = job
    out = RAW / f"{cond}_s{seed}.csv"
    if not out.exists():
        args = [str(EXE), "-batchmode", "-nographics", "-serve", "1", "-seed", str(seed), "-duration", str(DURATION),
                "-interval", str(INTERVAL), "-out", str(out.resolve()), "-logFile", str((RAW / f"{cond}_s{seed}.log").resolve())]
        subprocess.run(args + CONDITIONS[cond][1], check=True, timeout=900)
    return job


def main():
    RAW.mkdir(parents=True, exist_ok=True)
    jobs = [(c, s) for c in CONDITIONS for s in SEEDS]
    with ThreadPoolExecutor(max_workers=4) as pool:
        for cond, seed in pool.map(run, jobs):
            print("done", cond, seed, flush=True)

    with open(OUT / "runs.csv", "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        header_written = False
        for cond, seed in jobs:
            with open(RAW / f"{cond}_s{seed}.csv", encoding="utf-8") as r:
                rows = list(csv.reader(r))
            if not header_written:
                w.writerow(["condition", "label", "seed"] + rows[0])
                header_written = True
            for row in rows[1:]:
                w.writerow([cond, CONDITIONS[cond][0], seed] + row)
    print("merged ->", OUT / "runs.csv")


if __name__ == "__main__":
    main()
