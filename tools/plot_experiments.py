"""
Figures and summary for the report from docs/week10/data/runs.csv (written by run_experiments.py).
  python tools/plot_experiments.py
"""
import csv
import json
import statistics as st
from collections import defaultdict
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np

DATA = Path("docs/week10/data/runs.csv")
OUT = Path("docs/week10/images")
OUT.mkdir(parents=True, exist_ok=True)

ORDER = ["static", "lr0.001", "lr0.001_bounce", "lr0.11", "lr0.11_bounce", "lr0.11_tanhd"]
COLORS = {"static": "#7a7a7a", "lr0.001": "#e07b00", "lr0.001_bounce": "#b04aa6",
          "lr0.11": "#2a6fdb", "lr0.11_bounce": "#1a9e5c", "lr0.11_tanhd": "#d1495b"}
FREEZE = [("lr0.11", "lr0.11_freeze"), ("lr0.11_bounce", "lr0.11_bounce_freeze"), ("lr0.001", "lr0.001_freeze")]


def load():
    runs = defaultdict(lambda: defaultdict(list))  # cond -> seed -> rows
    labels = {}
    for r in csv.DictReader(DATA.open(encoding="utf-8")):
        runs[r["condition"]][int(r["seed"])].append(r)
        labels[r["condition"]] = r["label"]
    return runs, labels


def rate(rows):
    s = sum(float(r["window_saved"]) for r in rows)
    m = sum(float(r["window_missed"]) for r in rows)
    return s / (s + m) if s + m else 0.0


def main():
    runs, labels = load()
    conds = [c for c in ORDER if c in runs]
    n_seeds = len(next(iter(runs.values())))

    # 1. Learning curve: save rate per 30 s window
    fig, ax = plt.subplots(figsize=(11, 5))
    for c in conds:
        t = np.array([float(r["time_s"]) for r in next(iter(runs[c].values()))])
        m = np.array([[float(r["window_save_rate"]) for r in rows] for rows in runs[c].values()]) * 100
        mean, std = m.mean(axis=0), m.std(axis=0)
        ax.plot(t / 60, mean, color=COLORS[c], lw=2, label=labels[c])
        ax.fill_between(t / 60, np.clip(mean - std, 0, 100), np.clip(mean + std, 0, 100), color=COLORS[c], alpha=0.12)
    ax.set_xlabel("Oyun süresi (dakika)")
    ax.set_ylabel("Kurtarma oranı (%, 30 sn'lik dilimler)")
    ax.set_ylim(0, 102)
    ax.set_title(f"Raket topu ne kadar sürede yakalamayı öğreniyor? ({n_seeds} seed, çizgi: ortalama, gölge: ±1 std)")
    ax.grid(alpha=0.3)
    ax.legend(loc="lower right", fontsize=9)
    fig.tight_layout()
    fig.savefig(OUT / "learning_curves.png", dpi=140)
    plt.close(fig)

    # 2. First minute vs last five minutes
    summary = {"seeds": n_seeds, "conditions": {}}
    first, last = [], []
    for c in [c for c in ORDER + [f for _, f in FREEZE] if c in runs]:
        f = [rate(rows[:2]) * 100 for rows in runs[c].values()]
        l = [rate(rows[-10:]) * 100 for rows in runs[c].values()]
        whole = [rate(rows) * 100 for rows in runs[c].values()]
        samples = [float(rows[-1]["training_samples"]) for rows in runs[c].values()]
        serves = [float(rows[-1]["saved"]) + float(rows[-1]["missed"]) for rows in runs[c].values()]
        stuck = [float(rows[-1]["stuck_resets"]) for rows in runs[c].values()]
        if c in conds:
            first.append(f)
            last.append(l)
        summary["conditions"][c] = {
            "label": labels[c],
            "first_minute_pct": [round(st.mean(f), 1), round(st.stdev(f), 1)],
            "last_5_min_pct": [round(st.mean(l), 1), round(st.stdev(l), 1)],
            "whole_run_pct": [round(st.mean(whole), 1), round(st.stdev(whole), 1)],
            "last_5_min_min_max": [round(min(l), 1), round(max(l), 1)],
            "training_samples": round(st.mean(samples)),
            "samples_per_serve": round(st.mean(s / v for s, v in zip(samples, serves)), 1),
            "serves": round(st.mean(serves)),
            "stuck_resets": round(st.mean(stuck), 1),
        }
    fig, ax = plt.subplots(figsize=(12, 5))
    x = np.arange(len(conds))
    for off, data, name, alpha in [(-0.2, first, "İlk 1 dakika", 0.45), (0.2, last, "Son 5 dakika", 1.0)]:
        means = [st.mean(d) for d in data]
        stds = [st.stdev(d) for d in data]
        ax.bar(x + off, means, 0.4, yerr=stds, capsize=4, color=[COLORS[c] for c in conds], alpha=alpha, label=name)
        for xi, mv in zip(x + off, means):
            ax.text(xi, min(mv + 3, 103), f"{mv:.0f}", ha="center", fontsize=9)
    ax.set_xticks(x)
    ax.set_xticklabels([labels[c].replace(" (", "\n(").replace(" + ", "\n+ ") for c in conds], fontsize=9)
    ax.set_ylabel("Kurtarma oranı (%)")
    ax.set_ylim(0, 110)
    ax.set_title("Koşulların karşılaştırması (soluk: ilk 1 dakika, koyu: son 5 dakika; hata çubuğu: ±1 std)")
    ax.grid(axis="y", alpha=0.3)
    fig.tight_layout()
    fig.savefig(OUT / "comparison.png", dpi=140)
    plt.close(fig)

    # 3. Training samples per serve (does the bounce raycast enrich the training set?)
    fig, ax = plt.subplots(figsize=(9, 4.2))
    vals = [summary["conditions"][c]["samples_per_serve"] for c in conds if c != "static"]
    names = [labels[c] for c in conds if c != "static"]
    ax.barh(names, vals, color=[COLORS[c] for c in conds if c != "static"])
    for i, v in enumerate(vals):
        ax.text(v + 0.5, i, f"{v:.0f}", va="center")
    ax.set_xlabel("Servis başına eğitim örneği (ağın güncellendiği kare sayısı)")
    ax.set_title("Sekme ışını eğitim verisini artırıyor mu?")
    ax.grid(axis="x", alpha=0.3)
    fig.tight_layout()
    fig.savefig(OUT / "training_samples.png", dpi=140)
    plt.close(fig)

    # 4. Learned or only tracking? Same runs until minute 5, then the weights are frozen in one of them
    pairs = [(a, b) for a, b in FREEZE if a in runs and b in runs]
    if pairs:
        fig, axes = plt.subplots(1, len(pairs), figsize=(5 * len(pairs), 4.2), sharey=True)
        for ax, (a, b) in zip(np.atleast_1d(axes), pairs):
            for c, style, name in [(a, "-", "öğrenmeye devam"), (b, "--", "5. dakikada donduruldu")]:
                t = np.array([float(r["time_s"]) for r in next(iter(runs[c].values()))])
                m = np.array([[float(r["window_save_rate"]) for r in rows] for rows in runs[c].values()]) * 100
                ax.plot(t / 60, m.mean(axis=0), style, color=COLORS[a], lw=2, label=name)
            ax.axvline(5, color="#444", lw=1, ls=":")
            ax.set_title(labels[a])
            ax.set_xlabel("Oyun süresi (dakika)")
            ax.set_ylim(0, 102)
            ax.grid(alpha=0.3)
            ax.legend(loc="lower left", fontsize=9)
        np.atleast_1d(axes)[0].set_ylabel("Kurtarma oranı (%)")
        fig.suptitle("Ağ öğrendi mi, yoksa sadece anlık hedefi mi izliyor? (5. dakikadan sonra ağırlıklar sabit)")
        fig.tight_layout()
        fig.savefig(OUT / "freeze_test.png", dpi=140)
        plt.close(fig)

    (DATA.parent / "summary.json").write_text(json.dumps(summary, indent=1, ensure_ascii=False), encoding="utf-8")
    print(json.dumps(summary, indent=1, ensure_ascii=False))


if __name__ == "__main__":
    main()
