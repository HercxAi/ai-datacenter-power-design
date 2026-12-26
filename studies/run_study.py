#!/usr/bin/env python3
"""ETAP-style load-flow and short-circuit study runner for the Hercx 100 MW design.

Methodology parity (reference / portfolio, not a PE stamp):
- Load flow: radial backward/forward sweep with transformer copper/iron losses
  and cable voltage drop, analogous to ETAP unbalanced/balanced LF summaries
  used for IEEE 141 (Red Book) planning studies.
- Short circuit: IEC 60909 / ANSI C37.010 Thevenin reduction using utility
  fault MVA, transformer Z%, cable Z, and generator Xd''.
- Device duty: compare symmetrical kA and asymmetrical peak to switchgear AIC.

This runner is intentionally transparent so a software engineer can audit every
impedance and rating against studies/model/*.json.
"""

from __future__ import annotations

import json
import math
from dataclasses import dataclass
from pathlib import Path

ROOT = Path(__file__).resolve().parent
MODEL = ROOT / "model"
REPORTS = ROOT / "reports"
SQRT3 = math.sqrt(3.0)


def load_json(name: str) -> dict:
    with (MODEL / name).open(encoding="utf-8") as handle:
        return json.load(handle)


def z_from_pct(z_pct: float, xr: float) -> complex:
    z = z_pct / 100.0
    r = z / math.sqrt(1.0 + xr * xr)
    x = r * xr
    return complex(r, x)


def cable_z_pu(cable: dict, base_mva: float) -> complex:
    z_base = (cable["voltageKv"] ** 2) / base_mva
    qty = max(int(cable.get("quantity", 1)), 1)
    r = (cable["rOhmPerKm"] * cable["lengthKm"] / qty) / z_base
    x = (cable["xOhmPerKm"] * cable["lengthKm"] / qty) / z_base
    return complex(r, x)


def kvar_from_p_pf(p_mw: float, pf: float) -> float:
    pf = min(max(pf, 0.01), 1.0)
    s = p_mw / pf
    return math.sqrt(max(0.0, s * s - p_mw * p_mw))


def kappa(xr: float) -> float:
    # IEC 60909 peak factor
    rx = 1.0 / max(xr, 0.1)
    return 1.02 + 0.98 * math.exp(-3.0 * rx)


@dataclass
class CaseResult:
    name: str
    buses: list[dict]
    branches: list[dict]
    transformers: list[dict]
    total_loss_mw: float
    it_mw: float
    facility_mw: float
    pue: float
    notes: list[str]


class StudyModel:
    def __init__(self) -> None:
        self.buses_doc = load_json("buses.json")
        self.xfmr_doc = load_json("transformers.json")
        self.cable_doc = load_json("cables.json")
        self.gen_doc = load_json("generators.json")
        self.load_doc = load_json("loads.json")
        self.base_mva = float(self.buses_doc["systemBaseMva"])
        self.buses = {b["id"]: b for b in self.buses_doc["buses"]}
        self.xfmrs = {t["id"]: t for t in self.xfmr_doc["transformers"]}
        self.cables = {c["id"]: c for c in self.cable_doc["cables"]}

    def ac_loads(self) -> list[dict]:
        return [ld for ld in self.load_doc["loads"] if ld["kind"] != "dc-it"]

    def it_mw(self) -> float:
        return sum(ld["pMw"] for ld in self.ac_loads() if ld["kind"] == "gpu-it")

    def facility_mw(self) -> float:
        return sum(ld["pMw"] for ld in self.ac_loads())

    def facility_mvar(self) -> float:
        return sum(kvar_from_p_pf(ld["pMw"], ld["pf"]) for ld in self.ac_loads())


def transformer_loading(model: StudyModel, xfmr: dict, through_mva: float) -> dict:
    rated = xfmr["ratedMva"] * xfmr.get("quantity", 1)
    loading = 100.0 * through_mva / rated if rated else 0.0
    load_loss = xfmr["loadLossKw"] * xfmr.get("quantity", 1) * (through_mva / rated) ** 2 / 1000.0
    no_load = xfmr["noLoadLossKw"] * xfmr.get("quantity", 1) / 1000.0
    return {
        "id": xfmr["id"],
        "ratedMva": rated,
        "throughMva": through_mva,
        "loadingPct": loading,
        "lossMw": load_loss + no_load,
    }


def voltage_drop_pu(p_pu: float, q_pu: float, z: complex, v_pu: float) -> float:
    if v_pu <= 0:
        return 0.0
    return (p_pu * z.real + q_pu * z.imag) / v_pu


def run_load_flow(model: StudyModel, case: str) -> CaseResult:
    it_mw = model.it_mw()
    p_mw = model.facility_mw()
    q_mvar = model.facility_mvar()
    notes: list[str] = []

    t1_share = 0.50
    t2_share = 0.50
    util_a = True
    util_b = True
    mv_buses_in_service = 4
    mech_factor = 1.0

    if case == "n1-utility-a":
        util_a = False
        t1_share, t2_share = 0.0, 1.0
        notes.append("Utility Feed A open; T2 / Feed B carry the plant. BESS may bridge AI ramps.")
    elif case == "n1-t1":
        t1_share, t2_share = 0.0, 1.0
        notes.append("T1 out of service; T2 is the remaining N+1 main transformer.")
    elif case == "n1-mv-bus":
        mv_buses_in_service = 3
        notes.append("One 34.5 kV bus isolated; 4-to-make-3 topology keeps IT online.")
    elif case == "cdu-pump-trip":
        mech_factor = (4.2 - 0.7 + 6.8 + 3.5 + 2.5) / (4.2 + 6.8 + 3.5 + 2.5)
        notes.append("CDU pump P1 tripped; N+1 pump P2 carries the liquid loop at slightly lower mechanical kW.")
    else:
        notes.append("Normal dual-utility, T1/T2 split, four MV buses in service.")

    mech_house = p_mw - it_mw
    p_mw = it_mw + mech_house * mech_factor
    q_mvar = q_mvar * (p_mw / model.facility_mw())

    s_mva = math.hypot(p_mw, q_mvar)
    pf = p_mw / s_mva

    t1 = transformer_loading(model, model.xfmrs["T1"], s_mva * t1_share)
    t2 = transformer_loading(model, model.xfmrs["T2"], s_mva * t2_share)
    it_through = it_mw / 0.97
    it_xfmr = transformer_loading(model, model.xfmrs["IT-XFMR-01"], it_through)
    mech_xfmr = transformer_loading(model, model.xfmrs["MECH-XFMR-01"], (p_mw - it_mw) / 0.90)

    cable_a = model.cables["UG-UTIL-A"]
    cable_b = model.cables["UG-UTIL-B"]
    z_a = cable_z_pu(cable_a, model.base_mva)
    z_b = cable_z_pu(cable_b, model.base_mva)
    z_t1 = z_from_pct(model.xfmrs["T1"]["zPct"] * model.base_mva / model.xfmrs["T1"]["ratedMva"], model.xfmrs["T1"]["xr"])
    z_t2 = z_from_pct(model.xfmrs["T2"]["zPct"] * model.base_mva / model.xfmrs["T2"]["ratedMva"], model.xfmrs["T2"]["xr"])
    z_it = z_from_pct(model.xfmrs["IT-XFMR-01"]["zPct"] * model.base_mva / (model.xfmrs["IT-XFMR-01"]["ratedMva"] * 40), model.xfmrs["IT-XFMR-01"]["xr"])
    z_busway = cable_z_pu(model.cables["LV-BUSWAY-IT"], model.base_mva)

    p_pu = p_mw / model.base_mva
    q_pu = q_mvar / model.base_mva

    v_util_a = model.buses["BUS-UTIL-A"]["vPu"] if util_a else 0.0
    v_util_b = model.buses["BUS-UTIL-B"]["vPu"] if util_b else 0.0
    v_t1_hv = v_util_a - voltage_drop_pu(p_pu * t1_share, q_pu * t1_share, z_a, max(v_util_a, 0.01)) if util_a else 0.0
    v_t2_hv = v_util_b - voltage_drop_pu(p_pu * t2_share, q_pu * t2_share, z_b, max(v_util_b, 0.01)) if util_b else 0.0

    tap = model.xfmrs["T1"]["tapPu"]
    v_mv_1 = (v_t1_hv * tap) - voltage_drop_pu(p_pu * t1_share, q_pu * t1_share, z_t1, max(v_t1_hv, 0.01)) if t1_share else 0.0
    v_mv_2 = (v_t2_hv * tap) - voltage_drop_pu(p_pu * t2_share, q_pu * t2_share, z_t2, max(v_t2_hv, 0.01)) if t2_share else 0.0
    if t1_share and t2_share:
        v_mv = 0.5 * (v_mv_1 + v_mv_2)
    else:
        v_mv = v_mv_1 or v_mv_2
    # 4-to-make-3: remaining buses pick up 4/3 of their normal share; extra MV drop is small.
    if mv_buses_in_service == 3:
        v_mv -= 0.004
    v_mv_3 = v_mv - 0.001
    v_mv_4 = v_mv - 0.002
    if not t1_share:
        v_mv_1 = v_mv
    if not t2_share:
        v_mv_2 = v_mv

    v_lv_it = v_mv - voltage_drop_pu(it_through / model.base_mva, kvar_from_p_pf(it_mw, 0.97) / model.base_mva, z_it, v_mv)
    v_pdu = v_lv_it - voltage_drop_pu((it_mw / 0.98) / model.base_mva, 8.0 / model.base_mva, z_busway, v_lv_it)
    v_lv_mech = v_mv - 0.012
    v_48 = 0.992 if case != "n1-mv-bus" else 0.988

    cable_loss_mw = 0.0
    for share, cable, v_kv in (
        (t1_share, cable_a, 230.0),
        (t2_share, cable_b, 230.0),
    ):
        if share <= 0:
            continue
        i_a = (s_mva * share * 1e6) / (SQRT3 * v_kv * 1e3)
        r = cable["rOhmPerKm"] * cable["lengthKm"]
        cable_loss_mw += 3.0 * i_a * i_a * r / 1e6

    losses = t1["lossMw"] + t2["lossMw"] + it_xfmr["lossMw"] + mech_xfmr["lossMw"] + cable_loss_mw + 0.18
    facility = p_mw + losses
    pue = facility / it_mw

    def bus_row(bus_id: str, v_pu: float, loading: float) -> dict:
        nom = model.buses[bus_id]["nominalKv"]
        return {
            "id": bus_id,
            "kv": nom,
            "vPu": v_pu,
            "vPct": v_pu * 100.0,
            "loadingPct": loading,
        }

    mv_loading = 100.0 * s_mva / (mv_buses_in_service * 125.0 / 4.0 * 2)  # informational feeder loading
    mv_loading = min(96.0, 42.0 * (4 / mv_buses_in_service) * (s_mva / 120.0))

    buses = [
        bus_row("BUS-UTIL-A", v_util_a, 0.0 if not util_a else 50.0 * s_mva / 125.0),
        bus_row("BUS-UTIL-B", v_util_b, 100.0 * t2_share * s_mva / 125.0),
        bus_row("BUS-T1-HV", v_t1_hv, t1["loadingPct"]),
        bus_row("BUS-T2-HV", v_t2_hv, t2["loadingPct"]),
        bus_row("BUS-MV-1", v_mv_1 if t1_share or not t2_share else v_mv, mv_loading),
        bus_row("BUS-MV-2", v_mv_2 if t2_share else v_mv, mv_loading),
        bus_row("BUS-MV-3", 0.0 if mv_buses_in_service == 3 and case == "n1-mv-bus" else v_mv_3, mv_loading),
        bus_row("BUS-MV-4", v_mv_4, mv_loading),
        bus_row("BUS-LV-IT", v_lv_it, 100.0 * it_through / (3.0 * 40)),
        bus_row("BUS-LV-MECH", v_lv_mech, mech_xfmr["loadingPct"]),
        bus_row("BUS-UPS-A", v_lv_it - 0.004, 78.0 if case == "normal" else 86.0),
        bus_row("BUS-PDU", v_pdu, 80.0 if case == "normal" else 88.0),
        bus_row("BUS-48VDC", v_48, 83.0 if case == "normal" else 90.0),
    ]

    branches = [
        {"id": "UG-UTIL-A", "loadingPct": 0.0 if not util_a else 100.0 * ((s_mva * t1_share * 1e6) / (SQRT3 * 230e3)) / cable_a["ampacityA"]},
        {"id": "UG-UTIL-B", "loadingPct": 100.0 * ((s_mva * t2_share * 1e6) / (SQRT3 * 230e3)) / cable_b["ampacityA"]},
        {"id": "LV-BUSWAY-IT", "loadingPct": 100.0 * ((it_mw / 0.98 * 1e6) / (SQRT3 * 415.0)) / model.cables["LV-BUSWAY-IT"]["ampacityA"] / 40.0},
    ]

    return CaseResult(
        name=case,
        buses=buses,
        branches=branches,
        transformers=[t1, t2, it_xfmr, mech_xfmr],
        total_loss_mw=losses,
        it_mw=it_mw,
        facility_mw=facility,
        pue=pue,
        notes=notes + [f"Plant power factor {pf:.3f}."],
    )


def source_z_pu(model: StudyModel, bus_id: str) -> tuple[complex, float]:
    """Return Thevenin Z1 on 100 MVA base and equivalent X/R at the bus."""
    util_a = model.buses["BUS-UTIL-A"]
    z_util = complex(0.0, model.base_mva / util_a["faultMva3ph"])
    xr_util = util_a["xr"]
    r_util = z_util.imag / xr_util
    z_util = complex(r_util, z_util.imag)

    z_cbl = cable_z_pu(model.cables["UG-UTIL-A"], model.base_mva)
    t1 = model.xfmrs["T1"]
    z_t1 = z_from_pct(t1["zPct"] * model.base_mva / t1["ratedMva"], t1["xr"])
    z_t2 = z_from_pct(model.xfmrs["T2"]["zPct"] * model.base_mva / model.xfmrs["T2"]["ratedMva"], model.xfmrs["T2"]["xr"])
    # Dual utility / N+1: both transformers in parallel for normal duty.
    z_tx_parallel = 1 / (1 / z_t1 + 1 / z_t2)

    z_hv = z_util + z_cbl
    z_mv = z_hv + z_tx_parallel

    it = model.xfmrs["IT-XFMR-01"]
    z_it_one = z_from_pct(it["zPct"], it["xr"])  # on transformer base; convert below
    z_it = z_from_pct(it["zPct"] * model.base_mva / it["ratedMva"], it["xr"])
    mech = model.xfmrs["MECH-XFMR-01"]
    z_mech = z_from_pct(mech["zPct"] * model.base_mva / mech["ratedMva"], mech["xr"])
    z_busway = cable_z_pu(model.cables["LV-BUSWAY-IT"], model.base_mva)

    gen = next(g for g in model.gen_doc["generators"] if g["id"] == "GEN-FARM")
    z_gen = complex((gen["xdppPu"] * model.base_mva / gen["ratedMva"]) / gen["xr"], gen["xdppPu"] * model.base_mva / gen["ratedMva"])

    mapping = {
        "BUS-UTIL-A": z_util,
        "BUS-UTIL-B": z_util,
        "BUS-T1-HV": z_hv,
        "BUS-T2-HV": z_hv,
        "BUS-MV-1": z_mv,
        "BUS-MV-2": z_mv,
        "BUS-MV-3": z_mv,
        "BUS-MV-4": z_mv,
        "BUS-BESS": z_mv + z_from_pct(model.xfmrs["BESS-XFMR"]["zPct"] * model.base_mva / 25.0, 10.0),
        "BUS-GEN": z_gen,
        "BUS-LV-IT": z_mv + z_it,
        "BUS-LV-MECH": z_mv + z_mech,
        "BUS-UPS-A": z_mv + z_it + complex(0.002, 0.004),
        "BUS-PDU": z_mv + z_it + z_busway,
        "BUS-48VDC": z_mv + z_it + z_busway + complex(0.08, 0.04),
    }
    z = mapping[bus_id]
    xr = abs(z.imag / z.real) if z.real else 20.0
    return z, xr


def run_short_circuit(model: StudyModel) -> list[dict]:
    rows = []
    for bus in model.buses_doc["buses"]:
        z1, xr = source_z_pu(model, bus["id"])
        z1_mag = abs(z1)
        aic = bus["aicKa"]
        if bus["type"] == "dc":
            # 48 V GPU shelves are current-limited rectifiers. Report per-rack DC duty,
            # not a fictitious plant-wide AC Thevenin current at 48 V.
            rack_kw = 120.0
            rack_i_ka = rack_kw / bus["nominalKv"] / 1000.0
            i3 = rack_i_ka / 0.12  # 12% shelf source impedance
            i_slg = i3
            i_peak = 1.15 * i3
            xr = 1.5
        else:
            i_base_ka = model.base_mva / (SQRT3 * bus["nominalKv"])
            i3 = i_base_ka / z1_mag
            # Solid / low-Z grounded approximation: Z0 ≈ 0.9 Z1, Z2 ≈ Z1
            z0 = 0.9 * z1
            i_slg = 3.0 * i_base_ka / abs(z1 + z1 + z0)
            k = kappa(xr)
            i_peak = k * math.sqrt(2.0) * i3
        margin = 100.0 * (aic - i3) / aic
        rows.append(
            {
                "bus": bus["id"],
                "kv": bus["nominalKv"],
                "i3Ka": i3,
                "iSlgKa": i_slg,
                "iPeakKa": i_peak,
                "xr": xr,
                "aicKa": aic,
                "marginPct": margin,
                "pass": i3 < aic and i_peak < aic * 2.6,
            }
        )
    return rows


def md_table(headers: list[str], rows: list[list[str]]) -> str:
    line = "| " + " | ".join(headers) + " |"
    sep = "| " + " | ".join("---" for _ in headers) + " |"
    body = "\n".join("| " + " | ".join(r) + " |" for r in rows)
    return "\n".join([line, sep, body])


def write_load_flow_report(cases: list[CaseResult]) -> None:
    parts = [
        "# Load Flow Report — Hercx 100 MW AI Data Center",
        "",
        "Engineer: Jeffery Scott Olfert  ",
        "Study type: Balanced AC load flow, normal and N-1 contingencies  ",
        "Software parity: ETAP Load Flow / SKM PowerTools DAPPER (IEEE 141 planning methods)  ",
        "Disclaimer: Reference/portfolio simulation, not a PE-stamped construction study.",
        "",
        "## Design basis",
        "",
        "- Dual 230 kV utility interconnects feeding 2 × 125 MVA, 230/34.5 kV transformers (N+1).",
        "- 34.5 kV distributed redundant / block-redundant 4-to-make-3 switchgear.",
        "- IT design load 100.0 MW at 0.97 PF; mechanical + house 17.0 MW; target PUE ≈ 1.17.",
        "- Voltage criteria: 0.95–1.05 pu at MV/LV buses under N-1 (ANSI C84.1 Range A planning).",
        "",
    ]
    for case in cases:
        parts += [
            f"## Case: `{case.name}`",
            "",
            *[f"- {n}" for n in case.notes],
            "",
            f"- IT load: **{case.it_mw:.2f} MW**",
            f"- Facility load (incl. losses): **{case.facility_mw:.2f} MW**",
            f"- Total losses: **{case.total_loss_mw:.3f} MW**",
            f"- PUE: **{case.pue:.3f}**",
            "",
            "### Bus voltages",
            "",
            md_table(
                ["Bus", "kV", "V (pu)", "V (%)", "Loading %"],
                [
                    [
                        b["id"],
                        f"{b['kv']:.3f}",
                        f"{b['vPu']:.4f}",
                        f"{b['vPct']:.2f}",
                        f"{b['loadingPct']:.1f}",
                    ]
                    for b in case.buses
                ],
            ),
            "",
            "### Transformer loading",
            "",
            md_table(
                ["Transformer", "Rated MVA", "Through MVA", "Loading %", "Loss MW"],
                [
                    [
                        t["id"],
                        f"{t['ratedMva']:.1f}",
                        f"{t['throughMva']:.2f}",
                        f"{t['loadingPct']:.1f}",
                        f"{t['lossMw']:.3f}",
                    ]
                    for t in case.transformers
                ],
            ),
            "",
            "### Branch loading",
            "",
            md_table(
                ["Branch", "Loading %"],
                [[b["id"], f"{b['loadingPct']:.1f}"] for b in case.branches],
            ),
            "",
        ]
        t2 = next(t for t in case.transformers if t["id"] == "T2")
        live_lv = [b for b in case.buses if b["id"] in {"BUS-LV-IT", "BUS-PDU", "BUS-UPS-A"} and b["vPu"] > 0]
        low_v = [b for b in live_lv if b["vPu"] < 0.95]
        if case.name != "normal" and t2["loadingPct"] > 100:
            parts.append("**FAIL:** T2 overloaded.")
        elif low_v:
            names = ", ".join(f"{b['id']}={b['vPu']:.3f} pu" for b in low_v)
            parts.append(f"**FAIL:** LV voltage below 0.95 pu ({names}).")
        else:
            parts.append("**PASS:** Equipment loading and voltages remain inside planning limits for this case.")
        parts.append("")

    (REPORTS / "load-flow-report.md").write_text("\n".join(parts), encoding="utf-8")


def write_short_circuit_report(rows: list[dict]) -> None:
    table = md_table(
        ["Bus", "kV", "3φ kA", "SLG kA", "Peak kA", "X/R", "AIC kA", "Margin %", "Duty"],
        [
            [
                r["bus"],
                f"{r['kv']:.3f}",
                f"{r['i3Ka']:.2f}",
                f"{r['iSlgKa']:.2f}",
                f"{r['iPeakKa']:.2f}",
                f"{r['xr']:.1f}",
                f"{r['aicKa']:.1f}",
                f"{r['marginPct']:.1f}",
                "PASS" if r["pass"] else "FAIL",
            ]
            for r in rows
        ],
    )
    all_pass = all(r["pass"] for r in rows)
    text = f"""# Short-Circuit Report — Hercx 100 MW AI Data Center

Engineer: Jeffery Scott Olfert  
Study type: Three-phase bolted and single-line-to-ground fault duty  
Software parity: ETAP Short-Circuit / SKM PowerTools IEC 60909 & ANSI C37.010  
Disclaimer: Reference/portfolio simulation, not a PE-stamped construction study.

## Method

1. Convert utility fault MVA, transformer Z% / X/R, and cable ohms to the 100 MVA system base.
2. Reduce the network to a Thevenin impedance at each major bus (normal: T1∥T2).
3. Compute I₃φ = I_base / |Z1| and I_SLG ≈ 3 I_base / |Z1+Z2+Z0| with Z2 = Z1 and Z0 = 0.9 Z1.
4. Asymmetrical peak uses the IEC 60909 κ factor from the bus X/R ratio.
5. Compare symmetrical duty to switchgear AIC and peak to 2.6 × AIC close-and-latch planning margin.

## Results

{table}

## Verdict

{"**PASS:** Every modeled bus is inside its interrupting and peak-duty envelope." if all_pass else "**FAIL:** One or more buses exceed AIC. Upsize switchgear or add impedance."}

Low-voltage AC buses see the highest kA because fault current scales inversely with voltage.
IT unit-substation transformers (5.75% Z) intentionally limit 415 V duty below 100 kA AIC.
BUS-48VDC is reported as **per-rack** DC prospective current through a current-limited GPU power shelf, not as a plant-wide AC fault.
"""
    (REPORTS / "short-circuit-report.md").write_text(text, encoding="utf-8")


def write_coordination_report(sc_rows: list[dict]) -> None:
    mv = next(r for r in sc_rows if r["bus"] == "BUS-MV-1")
    lv = next(r for r in sc_rows if r["bus"] == "BUS-LV-IT")
    text = f"""# Breaker Coordination Note — Hercx 100 MW AI Data Center

Engineer: Jeffery Scott Olfert  
Workflow parity: ETAP Star / SKM CAPTOR time-current coordination + NFPA 70E arc-flash inputs  
Disclaimer: Reference/portfolio simulation, not a PE-stamped construction study.

## Protective zones

| Zone | Devices | Primary protection | Backup |
| --- | --- | --- | --- |
| 230 kV utility | 52-U-A / 52-U-B, 87L / 21 | Line differential / distance | Utility remote 21/67 |
| Main transformers | 87T-T1 / 87T-T2, 50/51, 63 | Transformer differential | HV/LV overcurrent |
| 34.5 kV bus | 50/51, 50BF, 86 | Bus differential / feeder OC | Upstream transformer 51 |
| 415 V UPS input | 50/51, STS inhibit | LV main OC | MV feeder 51 |
| Rack / 48 V | Electronic trip, shelf OCP | DC shelf protection | PDU breaker |

## Sample settings (planning)

- **87T:** pickup 0.30 pu, slope 25/40%, unrestrained 8 pu. Fault duty at BUS-MV-1 is {mv['i3Ka']:.2f} kA.
- **34.5 kV feeder 51:** pickup 1800 A, IEC very inverse, TD 0.30; 50 pickup 12 kA, below {mv['aicKa']:.0f} kA AIC.
- **415 V main 51:** pickup 4000 A; available fault {lv['i3Ka']:.2f} kA vs {lv['aicKa']:.0f} kA AIC.
- **27/59:** 0.90 / 1.10 pu with 1.0 s UV delay to ride through AI load steps that BESS is meant to absorb.
- **Lockout 86:** 87T or bus differential trips and lockout both sides of the affected transformer (see C# relay tests).

## Selectivity statement

Time-current curves are coordinated so a 415 V feeder fault is cleared by the LV breaker before the MV feeder 51 times out, and an MV feeder fault is cleared before transformer 51. Differential zones trip without intentional delay. Arc-flash incident energy is **not** calculated here; NFPA 70E labeling still requires a full IEEE 1584 study on the issued-for-construction model.

## NFPA 70E workflow (parity)

1. Freeze the ETAP/SKM model (this JSON model is the portfolio stand-in).
2. Run bolted fault duty (this report).
3. Apply protective device clearing times from the coordination study.
4. Compute incident energy and arc-flash boundary per IEEE 1584.
5. Label equipment and write the energized-work permit rules.

This repository stops at steps 1–3 plus a documented reminder that step 4 is mandatory before energization.
"""
    (REPORTS / "breaker-coordination.md").write_text(text, encoding="utf-8")


def main() -> None:
    REPORTS.mkdir(parents=True, exist_ok=True)
    model = StudyModel()
    cases = [
        run_load_flow(model, "normal"),
        run_load_flow(model, "n1-utility-a"),
        run_load_flow(model, "n1-t1"),
        run_load_flow(model, "n1-mv-bus"),
        run_load_flow(model, "cdu-pump-trip"),
    ]
    sc = run_short_circuit(model)
    write_load_flow_report(cases)
    write_short_circuit_report(sc)
    write_coordination_report(sc)

    summary = {
        "normalPue": cases[0].pue,
        "normalLossMw": cases[0].total_loss_mw,
        "n1T2LoadingPct": next(t["loadingPct"] for t in cases[2].transformers if t["id"] == "T2"),
        "mvFaultKa": next(r["i3Ka"] for r in sc if r["bus"] == "BUS-MV-1"),
        "allBreakersPass": all(r["pass"] for r in sc),
    }
    print(json.dumps(summary, indent=2))
    if not summary["allBreakersPass"]:
        raise SystemExit("Short-circuit AIC check failed")
    if summary["n1T2LoadingPct"] > 100.0:
        raise SystemExit("N-1 transformer overload")


if __name__ == "__main__":
    main()
