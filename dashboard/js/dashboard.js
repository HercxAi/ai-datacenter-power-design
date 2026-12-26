const scenarios = {
  normal: {
    label: "Normal 100 MW",
    it: 100, mech: 14.5, house: 2.5, bess: 0, gen: 0,
    utilA: 58.5, utilB: 58.5,
    util: "A+B online", ups: "2N online", mechLabel: "CDU / chillers",
    cool: 14.5, cdu: 4.2, ch: 6.8, dc: 3.5,
    cards: [
      ["N+1 Transformers", "T1 49% · T2 49%", "ok"],
      ["4-to-make-3 MV", "4 / 4 buses", "ok"],
      ["2N UPS / STS", "A+B online", "ok"],
      ["Standby fleet", "Gens standby · BESS idle", "ok"]
    ],
    alerts: [
      "Info: IT demand stable near 100 MW; BESS remains in reserve.",
      "Warning: UPS-B DC-link capacitor health 82% is trending toward replacement."
    ],
    buses: [
      ["BUS-UTIL-A", 230, 1.020, 48],
      ["BUS-UTIL-B", 230, 1.018, 48],
      ["BUS-MV-1", 34.5, 1.031, 43],
      ["BUS-MV-2", 34.5, 1.029, 43],
      ["BUS-LV-IT", 0.415, 1.012, 86],
      ["BUS-PDU", 0.415, 0.993, 80],
      ["BUS-48VDC", 0.048, 0.992, 83],
      ["BUS-LV-MECH", 0.480, 1.014, 72]
    ]
  },
  spike: {
    label: "AI Training Spike (+18 MW ramp)",
    it: 118, mech: 16.9, house: 2.5, bess: 12.4, gen: 0,
    utilA: 62.5, utilB: 62.5,
    util: "A+B online", ups: "2N · high load", mechLabel: "Cooling ramp",
    cool: 16.9, cdu: 4.8, ch: 7.6, dc: 4.5,
    cards: [
      ["N+1 Transformers", "T1 71% · T2 71%", "warn"],
      ["4-to-make-3 MV", "Within limits", "ok"],
      ["2N UPS / STS", "Load 91%", "warn"],
      ["BESS smoothing", "12.4 MW discharge", "warn"]
    ],
    alerts: [
      "Warning: AI training ramp projected; BESS dispatched to hold the 34.5 kV bus.",
      "Warning: T1 hot-spot 112.4 °C is above the 110 °C watch threshold.",
      "Warning: UPS-A load 91% leaves limited catcher margin."
    ],
    buses: [
      ["BUS-UTIL-A", 230, 1.016, 62],
      ["BUS-UTIL-B", 230, 1.014, 62],
      ["BUS-MV-1", 34.5, 1.012, 71],
      ["BUS-LV-IT", 0.415, 0.992, 91],
      ["BUS-PDU", 0.415, 0.978, 90],
      ["BUS-48VDC", 0.048, 0.986, 93],
      ["BUS-LV-MECH", 0.480, 1.004, 81]
    ]
  },
  utility: {
    label: "Utility Feed A Loss (N-1 Failover)",
    it: 100, mech: 14.5, house: 2.5, bess: 18, gen: 8.4,
    utilA: 0, utilB: 90.6,
    util: "Feed A lost", ups: "Battery → online", mechLabel: "Ride-through",
    cool: 14.5, cdu: 4.2, ch: 6.8, dc: 3.5,
    cards: [
      ["N+1 Transformers", "T2 carrying plant", "warn"],
      ["ATS / Feed B", "Aligned to Utility B", "warn"],
      ["2N UPS / STS", "BESS + battery bridge", "warn"],
      ["Genset sync", "8 units cranking/sync", "warn"]
    ],
    alerts: [
      "Critical: Utility Feed A open. ATS transferred to Feed B.",
      "Warning: BESS bridging 18 MW until gensets parallel.",
      "Info: GOOSE not asserted; T1 remains healthy."
    ],
    buses: [
      ["BUS-UTIL-A", 230, 0.000, 0],
      ["BUS-UTIL-B", 230, 1.018, 94],
      ["BUS-MV-1", 34.5, 1.014, 88],
      ["BUS-LV-IT", 0.415, 0.996, 86],
      ["BUS-PDU", 0.415, 0.976, 84],
      ["BUS-48VDC", 0.048, 0.990, 83],
      ["BUS-LV-MECH", 0.480, 1.002, 72]
    ]
  },
  t1: {
    label: "Transformer T1 Fault",
    it: 100, mech: 14.5, house: 2.5, bess: 8, gen: 0,
    utilA: 0, utilB: 109,
    util: "T1 locked out", ups: "2N online", mechLabel: "T2 fed",
    cool: 14.5, cdu: 4.2, ch: 6.8, dc: 3.5,
    cards: [
      ["N+1 Transformers", "T1 86 lockout · T2 97%", "bad"],
      ["4-to-make-3 MV", "Tied through T2", "warn"],
      ["87T / GOOSE", "Trip published", "bad"],
      ["2N UPS / STS", "IT remains dual path", "ok"]
    ],
    alerts: [
      "Critical: T1 hot-spot 128 °C and acetylene 3.4 ppm — 87T trip.",
      "Critical: 52-T1-S lockout after GOOSE trip.",
      "Warning: T2 hot-spot 108.5 °C under N-1 loading."
    ],
    buses: [
      ["BUS-UTIL-A", 230, 1.020, 0],
      ["BUS-UTIL-B", 230, 1.018, 94],
      ["BUS-MV-1", 34.5, 1.014, 92],
      ["BUS-LV-IT", 0.415, 0.996, 86],
      ["BUS-PDU", 0.415, 0.976, 84],
      ["BUS-48VDC", 0.048, 0.990, 83],
      ["BUS-LV-MECH", 0.480, 1.000, 72]
    ]
  },
  cdu: {
    label: "CDU Pump Trip",
    it: 100, mech: 13.7, house: 2.5, bess: 0, gen: 0,
    utilA: 58.1, utilB: 58.1,
    util: "A+B online", ups: "2N online", mechLabel: "P2 carrying loop",
    cool: 13.7, cdu: 3.4, ch: 6.8, dc: 3.5,
    cards: [
      ["N+1 Transformers", "Healthy", "ok"],
      ["4-to-make-3 MV", "4 / 4 buses", "ok"],
      ["2N UPS / STS", "IT unaffected", "ok"],
      ["N+1 cooling", "CDU-P2 online", "warn"]
    ],
    alerts: [
      "Critical: CDU-P1 pump trip — N+1 pump CDU-P2 carrying the liquid loop.",
      "Info: IT electrical path remains 2N; watch rack inlet temps."
    ],
    buses: [
      ["BUS-UTIL-A", 230, 1.020, 47],
      ["BUS-UTIL-B", 230, 1.018, 47],
      ["BUS-MV-1", 34.5, 1.031, 42],
      ["BUS-LV-IT", 0.415, 1.012, 86],
      ["BUS-PDU", 0.415, 0.993, 80],
      ["BUS-48VDC", 0.048, 0.992, 83],
      ["BUS-LV-MECH", 0.480, 1.016, 61]
    ]
  }
};

let current = "normal";
let t = 0;

function facility(s) { return s.it + s.mech + s.house; }
function pue(s) { return facility(s) / s.it; }

function render(s) {
  document.getElementById("scenario-label").textContent = s.label;
  document.getElementById("lbl-util").textContent = s.util;
  document.getElementById("lbl-ups").textContent = s.ups;
  document.getElementById("lbl-mech").textContent = s.mechLabel;
  document.getElementById("lbl-it").textContent = s.it.toFixed(1) + " MW IT";
  document.getElementById("lbl-cool").textContent = s.cool.toFixed(1) + " MW";
  document.getElementById("m-it").textContent = s.it.toFixed(1) + " MW";
  document.getElementById("m-mech").textContent = s.mech.toFixed(1) + " MW";
  document.getElementById("m-fac").textContent = facility(s).toFixed(1) + " MW";
  document.getElementById("m-pue").textContent = pue(s).toFixed(3);
  document.getElementById("c-cdu").textContent = s.cdu.toFixed(1) + " MW";
  document.getElementById("c-ch").textContent = s.ch.toFixed(1) + " MW";
  document.getElementById("c-dc").textContent = s.dc.toFixed(1) + " MW";
  document.getElementById("c-house").textContent = "2.5 MW";
  document.getElementById("c-util").textContent = s.utilA.toFixed(1) + " / " + s.utilB.toFixed(1) + " MW";
  document.getElementById("c-src").textContent = s.bess.toFixed(1) + " / " + s.gen.toFixed(1) + " MW";

  document.getElementById("status-cards").innerHTML = s.cards.map(([k, v, tone]) =>
    `<article class="card ${tone}"><span>${k}</span><strong>${v}</strong></article>`
  ).join("");

  document.getElementById("alerts").innerHTML = s.alerts.map(a => `<li>${a}</li>`).join("");
  document.getElementById("bus-body").innerHTML = s.buses.map(([id, kv, pu, load]) =>
    `<tr><td>${id}</td><td>${kv}</td><td>${pu.toFixed(3)}</td><td>${(pu * 100).toFixed(1)}</td><td>${load.toFixed(1)}</td></tr>`
  ).join("");
}

function applyLive(json) {
  if (!json || !json.buses) return;
  const s = scenarios[current];
  s.it = json.itLoadMw ?? s.it;
  s.mech = json.mechanicalLoadMw ?? s.mech;
  s.alerts = json.alerts?.length ? json.alerts : s.alerts;
  s.buses = json.buses.map(b => [b.id, b.nominalKv, b.voltagePu, b.loadingPct]);
  render(s);
}

async function tryLiveTelemetry() {
  const params = new URLSearchParams(window.location.search);
  if (params.get("live") !== "1") {
    return;
  }
  try {
    const res = await fetch("telemetry/live.json", { cache: "no-store" });
    if (res.ok) {
      applyLive(await res.json());
    }
  } catch (_) { /* file:// or offline: built-in scenarios still run */ }
}

document.querySelectorAll(".controls button").forEach(btn => {
  btn.addEventListener("click", () => {
    document.querySelectorAll(".controls button").forEach(b => b.classList.remove("active"));
    btn.classList.add("active");
    current = btn.dataset.scenario;
    render(scenarios[current]);
  });
});

setInterval(() => {
  t += 1;
  document.getElementById("tick").textContent = "t = " + t + " s";
}, 1000);

render(scenarios.normal);
tryLiveTelemetry();
