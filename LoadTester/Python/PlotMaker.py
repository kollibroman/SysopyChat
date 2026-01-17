# Language: python
import argparse
import pandas as pd
import matplotlib.pyplot as plt


# ---- Polish naming (columns + labels) ----
PL_COL = {
    "timestampUtc": "czasUTC",
    "runId": "idUruchomienia",
    "clientId": "idKlienta",
    "clientsTotal": "liczbaKlientow",
    "loadMsgsPerSecPerClient": "obciazenieWiadomosciNaSekNaKlienta",
    "pingIntervalMs": "interwalPingMs",
    "rttMs": "rttMs",
    "ok": "ok",
    "details": "szczegoly",

    "srcClientId": "idKlientaNadawca",
    "dstClientId": "idKlientaOdbiorca",
    "srcPort": "portZrodlowy",
    "dstPort": "portDocelowy",
    "msgId": "idWiadomosci",
    "latencyMs": "opoznienieMs",
}

PL_VALUE_LABEL = {
    "rttMs": "RTT [ms]",
    "latencyMs": "Opóźnienie [ms]",
}

PL_TITLES = {
    "rttMs_timeseries": "RTT w czasie",
    "latencyMs_timeseries": "Opóźnienie wiadomości (klient→klient) w czasie",
    "rttMs_rolling": "RTT – kroczące percentyle p50/p95",
    "latencyMs_rolling": "Opóźnienie – kroczące percentyle p50/p95",
    "rttMs_hist": "Rozkład RTT",
    "latencyMs_hist": "Rozkład opóźnień (klient→klient)",
}


def _to_datetime_utc(s):
    return pd.to_datetime(s, utc=True, errors="coerce")


def _ensure_numeric(df, col):
    df[col] = pd.to_numeric(df[col], errors="coerce")
    return df


def _relative_seconds(dt_series):
    t0 = dt_series.iloc[0]
    return (dt_series - t0).dt.total_seconds()


def _rename_columns_to_polish(df):
    # Only rename columns that exist in the file
    existing = {k: v for k, v in PL_COL.items() if k in df.columns}
    return df.rename(columns=existing)


def plot_timeseries(df, value_col, out_path, title):
    # value_col is already renamed to PL (e.g., "rttMs" or "opoznienieMs")
    time_col = PL_COL["timestampUtc"]  # "czasUTC"

    d = df.dropna(subset=[time_col, value_col]).copy()
    if d.empty:
        print(f"[warn] brak danych do wykresu dla {value_col}")
        return

    d = d.sort_values(time_col)
    d["t_sec"] = _relative_seconds(d[time_col])

    plt.figure(figsize=(12, 5))
    ax = plt.gca()

    # If Polish clientId exists, draw faded per-client traces
    client_col = PL_COL.get("clientId", "idKlienta")
    if client_col in d.columns:
        for _, g in d.groupby(client_col):
            ax.plot(g["t_sec"], g[value_col], linewidth=0.8, alpha=0.25)
        ax.plot([], [], label="ślady per-klient (przygaszone)")
    else:
        ax.plot(d["t_sec"], d[value_col], linewidth=0.9, alpha=0.6, label=value_col)

    p50 = d[value_col].quantile(0.50)
    p95 = d[value_col].quantile(0.95)
    ax.axhline(p50, linestyle="--", linewidth=1, label=f"p50={p50:.2f} ms")
    ax.axhline(p95, linestyle="--", linewidth=1, label=f"p95={p95:.2f} ms")

    ax.set_title(title)
    ax.set_xlabel("czas od startu [s]")
    ax.set_ylabel(f"{value_col} [ms]" if value_col.lower().endswith("ms") else value_col)
    ax.grid(True, alpha=0.3)
    ax.legend()
    plt.tight_layout()
    plt.savefig(out_path, dpi=160)
    plt.close()
    print(f"[ok] zapisano {out_path}")


def plot_rolling_p50_p95(df, value_col, out_path, title, window_seconds):
    time_col = PL_COL["timestampUtc"]  # "czasUTC"

    d = df.dropna(subset=[time_col, value_col]).copy()
    if d.empty:
        print(f"[warn] brak danych do wykresu dla {value_col}")
        return

    d = d.sort_values(time_col).set_index(time_col)

    roll = d[value_col].rolling(f"{window_seconds}s")
    p50 = roll.quantile(0.50)
    p95 = roll.quantile(0.95)

    x = (p50.index - p50.index[0]).total_seconds()

    plt.figure(figsize=(12, 5))
    ax = plt.gca()
    ax.plot(x, p50.values, label=f"kroczące p50 ({window_seconds}s)")
    ax.plot(x, p95.values, label=f"kroczące p95 ({window_seconds}s)")

    ax.set_title(title)
    ax.set_xlabel("czas od startu [s]")
    ax.set_ylabel(f"{value_col} [ms]" if value_col.lower().endswith("ms") else value_col)
    ax.grid(True, alpha=0.3)
    ax.legend()
    plt.tight_layout()
    plt.savefig(out_path, dpi=160)
    plt.close()
    print(f"[ok] zapisano {out_path}")


def plot_histogram(df, value_col, out_path, title, bins=60):
    d = df.dropna(subset=[value_col]).copy()
    if d.empty:
        print(f"[warn] brak danych do wykresu dla {value_col}")
        return

    plt.figure(figsize=(10, 5))
    ax = plt.gca()
    ax.hist(d[value_col], bins=bins, alpha=0.85)
    ax.set_title(title)
    ax.set_xlabel(f"{value_col} [ms]" if value_col.lower().endswith("ms") else value_col)
    ax.set_ylabel("liczba próbek")
    ax.grid(True, alpha=0.25)
    plt.tight_layout()
    plt.savefig(out_path, dpi=160)
    plt.close()
    print(f"[ok] zapisano {out_path}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("csv", help="Ścieżka do CSV (np. out/rtt.csv lub out/routed_latency.csv)")
    ap.add_argument("--value", default=None, help="Kolumna wartości (domyślnie: opoznienieMs/latencyMs jeśli jest, inaczej rttMs)")
    ap.add_argument("--outPrefix", default="./out/wykres", help="Prefiks nazw wyjściowych plików PNG")
    ap.add_argument("--windowSeconds", type=int, default=5, help="Rozmiar okna kroczącego (sekundy)")
    ap.add_argument("--bins", type=int, default=60, help="Liczba kubełków histogramu")
    args = ap.parse_args()

    df = pd.read_csv(args.csv)

    if "timestampUtc" not in df.columns:
        raise SystemExit("CSV musi zawierać kolumnę 'timestampUtc'")

    # Parse time then rename columns to Polish
    df["timestampUtc"] = _to_datetime_utc(df["timestampUtc"])
    df = df.dropna(subset=["timestampUtc"])
    df = _rename_columns_to_polish(df)

    time_col_pl = PL_COL["timestampUtc"]  # "czasUTC"

    # Detect which metric we have
    value_col_raw = args.value
    if value_col_raw is None:
        if "latencyMs" in df.columns:
            value_col_raw = "latencyMs"
        elif "rttMs" in df.columns:
            value_col_raw = "rttMs"
        else:
            # maybe already renamed in a different pipeline; show columns
            raise SystemExit("Nie znaleziono 'latencyMs' ani 'rttMs'. Podaj --value <nazwa_kolumny>.")

    # If user passed English name and we renamed, map it to Polish
    value_col = PL_COL.get(value_col_raw, value_col_raw)

    df = _ensure_numeric(df, value_col)

    # Polish titles
    title_timeseries = PL_TITLES.get(f"{value_col_raw}_timeseries", f"{value_col} w czasie")
    title_rolling = PL_TITLES.get(f"{value_col_raw}_rolling", f"{value_col} – kroczące p50/p95")
    title_hist = PL_TITLES.get(f"{value_col_raw}_hist", f"Rozkład: {value_col}")

    plot_timeseries(
        df=df,
        value_col=value_col,
        out_path=f"{args.outPrefix}_{value_col_raw}_czas.png",
        title=title_timeseries
    )

    plot_rolling_p50_p95(
        df=df,
        value_col=value_col,
        out_path=f"{args.outPrefix}_{value_col_raw}_kroczace_p50_p95.png",
        title=title_rolling,
        window_seconds=args.windowSeconds
    )

    plot_histogram(
        df=df,
        value_col=value_col,
        out_path=f"{args.outPrefix}_{value_col_raw}_histogram.png",
        title=title_hist,
        bins=args.bins
    )


if __name__ == "__main__":
    main()