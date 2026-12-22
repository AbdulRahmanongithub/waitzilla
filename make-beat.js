// Synthesizes an original 32-second looping dance beat (120 BPM, 64 beats) as a WAV file.
const fs = require('fs'), path = require('path');
const SR = 44100, BEAT = SR / 2, STEP = BEAT / 4, N = BEAT * 64;
const L = new Float32Array(N), R = new Float32Array(N);
let seed = 7; const noise = () => ((seed = (seed * 16807) % 2147483647) / 1073741823.5) - 1;
// Tails wrap round to the start so the loop is seamless.
function put(step, secs, pan, fn) {
  const s = Math.round(step * STEP), len = Math.floor(secs * SR);
  for (let i = 0; i < len; i++) { const v = fn(i / SR) * Math.min(1, (len - i) / 200), k = (s + i) % N; L[k] += v * (1 - pan); R[k] += v * (1 + pan); }
}
const TAU = Math.PI * 2, hz = m => 440 * 2 ** ((m - 69) / 12);
const kick = (s, g) => put(s, .3, 0, t => g * Math.sin(TAU * (48 * t + 5 * (1 - Math.exp(-t * 35)))) * Math.exp(-t * 11));
const slap = (s, g) => { let p = 0; put(s, .14, .2, t => { const x = noise(), h = x - p; p = x; return g * (h * .5 * Math.exp(-t * 60) + .7 * Math.sin(TAU * (330 * t + 2 * (1 - Math.exp(-t * 60)))) * Math.exp(-t * 32)); }); };
const tom = (s, g, f) => put(s, .25, -.25, t => g * Math.sin(TAU * (f * t + 1.5 * (1 - Math.exp(-t * 30)))) * Math.exp(-t * 14));
const shake = (s, g) => { let p = 0; put(s, .05, .35, t => { const x = noise(), h = x - p; p = x; return g * h * Math.exp(-t * 70); }); };
const bass = (s, m, d) => put(s, d, 0, t => .3 * Math.tanh(2 * Math.sin(TAU * hz(m) * t)) * Math.min(1, t * 150) * Math.exp(-t * 4));
const reed = (s, m, d) => put(s, d, -.1, t => { let v = 0; const ph = TAU * hz(m) * t + .12 * Math.sin(TAU * 5.5 * t) * Math.min(1, t * 6); for (let k = 1; k < 8; k++) v += Math.sin(ph * k) / (k + (k % 2 ? 0 : 1.5)); return .13 * v * Math.min(1, t * 60) * Math.min(1, (d - t) * 25); });

const A = [[0,69,2],[2,72,1],[3,74,3],[6,72,2],[8,76,3],[11,74,1],[12,72,2],[14,69,2]];
const B = [[0,67,2],[2,69,1],[3,72,3],[6,69,2],[8,67,2],[10,64,2],[12,69,4]];
const C = [[0,81,3],[3,79,1],[4,76,2],[6,79,2],[8,76,1],[9,74,1],[10,72,2],[12,74,4]];
const tune = [null, null, null, null, A, B, A, B, C, B, C, B, null, null, A, B];
const roots = [45, 45, 43, 45];
for (let bar = 0; bar < 16; bar++) {
  const o = bar * 16, r = roots[bar % 4], full = bar >= 2;
  for (const s of [0, 4, 8, 12]) kick(o + s, .75);
  for (const s of [3, 6, 11, 14]) slap(o + s, .5);
  for (const s of [4, 12]) slap(o + s, .7);
  for (const [s, f] of [[0, 110], [3, 150], [7, 110], [8, 110], [10, 150], [13, 170]]) tom(o + s, .4, f);
  if (full) { for (let s = 0; s < 16; s++) shake(o + s, s % 4 === 2 ? .22 : .1); for (const s of [0, 3, 6, 8, 11, 14]) bass(o + s, r + (s === 14 ? 7 : 0), .3); }
  if (bar % 4 === 3) for (let s = 12; s < 16; s += .5) slap(o + s, .3 + (s - 12) * .08);
  if (tune[bar]) for (const [s, m, d] of tune[bar]) reed(o + s, m, d * STEP / SR);
}
let peak = 0; for (let i = 0; i < N; i++) { L[i] = Math.tanh(L[i]); R[i] = Math.tanh(R[i]); peak = Math.max(peak, Math.abs(L[i]), Math.abs(R[i])); }
const b = Buffer.alloc(44 + N * 4);
b.write('RIFF', 0); b.writeUInt32LE(36 + N * 4, 4); b.write('WAVEfmt ', 8); b.writeUInt32LE(16, 16); b.writeUInt16LE(1, 20); b.writeUInt16LE(2, 22);
b.writeUInt32LE(SR, 24); b.writeUInt32LE(SR * 4, 28); b.writeUInt16LE(4, 32); b.writeUInt16LE(16, 34); b.write('data', 36); b.writeUInt32LE(N * 4, 40);
for (let i = 0; i < N; i++) { b.writeInt16LE(L[i] / peak * 29000, 44 + i * 4); b.writeInt16LE(R[i] / peak * 29000, 46 + i * 4); }
// "zz-" sorts last, so any song the user adds is picked first.
fs.writeFileSync(path.join(__dirname, 'music', 'zz-original-beat.wav'), b);
