// Synthesizes the stickman fight's music (32 seconds, 120 BPM, 64 beats) and its sounds into builtin/fight. No samples.
const fs = require('fs'), path = require('path');
const SR = 44100, STEP = SR / 8, TAU = Math.PI * 2, hz = m => 440 * 2 ** ((m - 69) / 12), out = path.join(__dirname, 'builtin', 'fight');
fs.mkdirSync(out, { recursive: true });
let seed = 11; const noise = () => ((seed = (seed * 16807) % 2147483647) / 1073741823.5) - 1;
let L, R;
const start = secs => { L = new Float32Array(Math.round(secs * SR)); R = new Float32Array(L.length); };
function put(step, secs, pan, fn) {   // tails wrap to the start, so the music loops cleanly
  const s = Math.round(step * STEP), len = Math.floor(secs * SR);
  for (let i = 0; i < len; i++) { const v = fn(i / SR) * Math.min(1, (len - i) / 200), k = (s + i) % L.length; L[k] += v * (1 - pan); R[k] += v * (1 + pan); }
}
function save(name, level) {
  let peak = 0; const n = L.length; for (let i = 0; i < n; i++) { L[i] = Math.tanh(L[i]); R[i] = Math.tanh(R[i]); peak = Math.max(peak, Math.abs(L[i]), Math.abs(R[i])); }
  const b = Buffer.alloc(44 + n * 4); b.write('RIFF', 0); b.writeUInt32LE(36 + n * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22);
  b.writeUInt32LE(SR, 24); b.writeUInt32LE(SR * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(n * 4, 40);
  for (let i = 0; i < n; i++) { b.writeInt16LE(L[i] / peak * level * 32000, 44 + i * 4); b.writeInt16LE(R[i] / peak * level * 32000, 46 + i * 4); }
  fs.writeFileSync(path.join(out, name + '.wav'), b);
}
const low = k => { let p = 0; return x => p += (x - p) * k; };

// ---- music: driving E minor, with a rest from the lead every other phrase
start(32);
const kick = (s, g) => put(s, .28, 0, t => g * Math.sin(TAU * (47 * t + 5 * (1 - Math.exp(-t * 38)))) * Math.exp(-t * 11));
const snare = (s, g) => { const f = low(.6); put(s, .2, 0, t => { const x = noise(); return g * ((x - f(x)) * .9 * Math.exp(-t * 22) + .5 * Math.sin(TAU * 190 * t) * Math.exp(-t * 28)); }); };
const hat = (s, g) => { const f = low(.5); put(s, .05, .3, t => { const x = noise(); return g * (x - f(x)) * Math.exp(-t * 75); }); };
const bass = (s, m, d) => { const f = low(.16); put(s, d, 0, t => { let v = 0; for (let k = 1; k < 9; k++) v += Math.sin(TAU * hz(m) * k * t) / k; return .34 * f(Math.tanh(1.8 * v)) * Math.min(1, t * 250) * Math.min(1, (d - t) * 50); }); };
const lead = (s, m, d, g, pan) => put(s, d, pan, t => { let v = 0; for (const c of [.995, 1, 1.006]) for (let k = 1; k < 8; k++) v += Math.sin(TAU * hz(m) * c * k * t + k) / k; return g * v * Math.min(1, t * 80) * Math.min(1, (d - t) * 20) * Math.exp(-t * 1.5); });
const stab = (s, ms, d) => ms.forEach((m, i) => lead(s, m, d, .045, (i - 1) * .4));
const S = STEP / SR, chords = [[28, [64, 67, 71]], [24, [60, 64, 67]], [26, [62, 66, 69]], [23, [59, 63, 66]]];
const tuneA = [[0, 76, 3], [3, 79, 3], [6, 78, 2], [8, 76, 3], [11, 74, 1], [12, 76, 4]], tuneB = [[0, 72, 3], [3, 76, 3], [6, 79, 2], [8, 78, 2], [10, 74, 2], [12, 71, 4]];
for (let bar = 0; bar < 16; bar++) {
  const o = bar * 16, [root, notes] = chords[bar % 4];
  for (const s of [0, 3, 8, 10]) kick(o + s, .85); for (const s of [4, 12]) snare(o + s, .6);
  for (let s = 0; s < 16; s++) hat(o + s, s % 4 === 2 ? .3 : .13);
  for (let s = 0; s < 16; s++) if (s % 4 !== 0 || s === 0) bass(o + s, root + 12 + (s % 8 === 7 ? 12 : 0), S * .85);
  for (const s of [0, 6, 12]) stab(o + s, notes, S * 1.6);
  for (let s = 0; s < 16; s += 2) lead(o + s, notes[(s / 2) % 3] + 12, S * 1.2, .022, s % 4 ? .5 : -.5);
  if (bar % 8 > 3) for (const [s, m, d] of bar % 2 ? tuneB : tuneA) lead(o + s, m, d * S * .95, .075, 0);
  if (bar % 4 === 3) for (let s = 12; s < 16; s += .5) snare(o + s, .2 + (s - 12) * .1);
}
save('music', .85);

// ---- sounds
const one = (name, secs, level, fn) => { start(secs); put(0, secs, 0, fn); save(name, level); };
{ const f = low(.45); one('hit', .16, .55, t => 1.2 * f(noise()) * Math.exp(-t * 45) + .7 * Math.sin(TAU * (110 * t + 2 * (1 - Math.exp(-t * 50)))) * Math.exp(-t * 26)); }
{ const f = low(.4); one('big', .3, .85, t => 1.5 * f(noise()) * Math.exp(-t * 28) + 1.2 * Math.sin(TAU * (62 * t + 4 * (1 - Math.exp(-t * 38)))) * Math.exp(-t * 12)); }
{ const f = low(.08); one('fall', .5, .8, t => 2.5 * f(noise()) * Math.exp(-t * 9) + 1.1 * Math.sin(TAU * (42 * t + 3 * (1 - Math.exp(-t * 25)))) * Math.exp(-t * 9)); }
{ const f = low(.5), g = low(.03); one('shot', .55, .8, t => { const x = noise(); return 2.2 * f(x) * Math.exp(-t * 42) + 3.5 * g(x) * Math.exp(-t * 9) + 1.2 * Math.sin(TAU * (55 * t + 5 * (1 - Math.exp(-t * 60)))) * Math.exp(-t * 18); }); }
one('clash', .6, .5, t => [1730, 2590, 3370, 4210, 5480].reduce((v, h, i) => v + Math.sin(TAU * h * t + i) * Math.exp(-t * (7 + i * 3)) / (i + 1.5), 0) + noise() * .8 * Math.exp(-t * 90));
{ let p = 0, q = 0; one('swing', .2, .4, t => { const k = .06 + .5 * Math.sin(Math.PI * t / .2); p += (noise() - p) * k; q += (p - q) * .05; return (p - q) * Math.sin(Math.PI * t / .2) ** 2; }); }
{ let p = 0, q = 0; one('slash', .4, .75, t => { p += (noise() - p) * (.9 - t * 1.8); q += (p - q) * .12; return 1.4 * (p - q) * Math.min(1, t * 60) * Math.exp(-t * 11) + .3 * Math.sin(TAU * (3200 - 3500 * t) * t) * Math.exp(-t * 14); }); }
one('draw', .35, .35, t => .5 * noise() * Math.exp(-t * 60) + (t > .09 ? .8 * noise() * Math.exp(-(t - .09) * 70) + .3 * Math.sin(TAU * 2900 * t) * Math.exp(-(t - .09) * 16) : 0));
{ const f = low(.2); let a = 0; one('charge', 1.05, .55, t => { const u = t / 1.05; a += TAU * (90 + 520 * u * u) / SR; return (.5 * Math.sin(a) + .3 * Math.sin(a * 1.5) + 1.2 * f(noise()) * u) * u * (1 + .4 * Math.sin(TAU * 14 * t)) * Math.min(1, (1.05 - t) * 30); }); }
{ const f = low(.3); one('beam', 1.1, .6, t => (.6 * Math.tanh(3 * Math.sin(TAU * (105 + 30 * t) * t)) + .3 * Math.sin(TAU * 420 * t + 3 * Math.sin(TAU * 31 * t)) + 1.1 * f(noise())) * Math.min(1, t * 40) * Math.min(1, (1.1 - t) * 25)); }
{ const f = low(.35), g = low(.02); one('boom', 1.4, 1, t => { const x = noise(); return 2 * f(x) * Math.exp(-t * 16) + 7 * g(x) * Math.exp(-t * 3.2) + 1.5 * Math.sin(TAU * (34 * t + 5 * (1 - Math.exp(-t * 20)))) * Math.exp(-t * 4); }); }
