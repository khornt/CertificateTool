// Generates the CertTool background as SVG (deterministic).
const fs = require('fs');
const W = 2560, H = 1600;
const out = process.argv[2];

// Deterministic PRNG so the artwork is reproducible.
let seed = 0x5eb8ff;
const rnd = () => ((seed = (seed * 1664525 + 1013904223) >>> 0) / 4294967296);
const b64 = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/';
const line = n => Array.from({ length: n }, () => b64[Math.floor(rnd() * 64)]).join('');

const accent = '#5EB8FF';
let s = [];
s.push(`<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${H}" viewBox="0 0 ${W} ${H}">
<defs>
  <linearGradient id="base" x1="0" y1="0" x2="1" y2="1">
    <stop offset="0" stop-color="#0B1220"/>
    <stop offset="0.55" stop-color="#0C1424"/>
    <stop offset="1" stop-color="#08101C"/>
  </linearGradient>
  <radialGradient id="glowA" cx="0.78" cy="0.12" r="0.55">
    <stop offset="0" stop-color="${accent}" stop-opacity="0.13"/>
    <stop offset="1" stop-color="${accent}" stop-opacity="0"/>
  </radialGradient>
  <radialGradient id="glowB" cx="0.18" cy="0.95" r="0.6">
    <stop offset="0" stop-color="#5B6CFF" stop-opacity="0.08"/>
    <stop offset="1" stop-color="#5B6CFF" stop-opacity="0"/>
  </radialGradient>
  <pattern id="dots" width="28" height="28" patternUnits="userSpaceOnUse">
    <circle cx="14" cy="14" r="1.1" fill="#9FB4D6" fill-opacity="0.10"/>
  </pattern>
  <radialGradient id="dotFade" cx="0.7" cy="0.45" r="0.75">
    <stop offset="0" stop-color="#fff" stop-opacity="1"/>
    <stop offset="1" stop-color="#fff" stop-opacity="0.15"/>
  </radialGradient>
  <mask id="dotMask"><rect width="${W}" height="${H}" fill="url(#dotFade)"/></mask>
  <linearGradient id="textFade" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#fff" stop-opacity="0.6"/>
    <stop offset="0.12" stop-color="#fff" stop-opacity="1"/>
    <stop offset="0.8" stop-color="#fff" stop-opacity="1"/>
    <stop offset="1" stop-color="#fff" stop-opacity="0"/>
  </linearGradient>
  <mask id="textMask"><rect width="${W}" height="${H}" fill="url(#textFade)"/></mask>
  <linearGradient id="vignette" x1="0" y1="0" x2="0" y2="1">
    <stop offset="0" stop-color="#000" stop-opacity="0.25"/>
    <stop offset="0.3" stop-color="#000" stop-opacity="0"/>
    <stop offset="1" stop-color="#000" stop-opacity="0.3"/>
  </linearGradient>
</defs>
<rect width="${W}" height="${H}" fill="url(#base)"/>
<rect width="${W}" height="${H}" fill="url(#glowA)"/>
<rect width="${W}" height="${H}" fill="url(#glowB)"/>
<rect width="${W}" height="${H}" fill="url(#dots)" mask="url(#dotMask)"/>`);

// Faint PEM block down the right-hand side.
const tx = 1880, ty = 140, lh = 30;
let t = [`<g mask="url(#textMask)" font-family="Cascadia Mono, Consolas, monospace" font-size="19" fill="#8FB8E8" fill-opacity="0.075">`];
t.push(`<text x="${tx}" y="${ty}">-----BEGIN CERTIFICATE-----</text>`);
let y = ty + lh;
for (let i = 0; i < 44; i++, y += lh) t.push(`<text x="${tx}" y="${y}">${line(i === 43 ? 28 : 40)}</text>`);
t.push(`<text x="${tx}" y="${y}">-----END CERTIFICATE-----</text></g>`);
s.push(t.join('\n'));

// Chain of trust: root -> intermediate -> leaf certificates.
const node = (x, y, w, h, op, label) => `
  <g transform="translate(${x - w / 2},${y - h / 2})">
    <rect width="${w}" height="${h}" rx="14" fill="${accent}" fill-opacity="${op * 0.06}" stroke="${accent}" stroke-opacity="${op * 0.55}" stroke-width="1.6"/>
    <circle cx="30" cy="${h / 2}" r="11" fill="none" stroke="${accent}" stroke-opacity="${op * 0.7}" stroke-width="1.6"/>
    <circle cx="30" cy="${h / 2}" r="3.5" fill="${accent}" fill-opacity="${op * 0.8}"/>
    <rect x="56" y="${h / 2 - 12}" width="${w * 0.26}" height="5" rx="2.5" fill="${accent}" fill-opacity="${op * 0.45}"/>
    <rect x="56" y="${h / 2 + 3}" width="${w * 0.17}" height="5" rx="2.5" fill="#9FB4D6" fill-opacity="${op * 0.3}"/>
    <text x="${w - 18}" y="${h / 2 + 5}" text-anchor="end" font-family="Segoe UI, sans-serif" font-size="13" letter-spacing="1.5" fill="${accent}" fill-opacity="${op * 0.55}">${label}</text>
  </g>`;
const link = (x1, y1, x2, y2, op) => {
  const my = (y1 + y2) / 2;
  return `<path d="M${x1} ${y1} C${x1} ${my} ${x2} ${my} ${x2} ${y2}" fill="none" stroke="${accent}" stroke-opacity="${op}" stroke-width="1.4"/>
  <circle cx="${x2}" cy="${y2}" r="3" fill="${accent}" fill-opacity="${op * 1.6}"/>`;
};
const R = { x: 1560, y: 960 }, I = { x: 1560, y: 1150 };
const L = [{ x: 1340, y: 1340 }, { x: 1560, y: 1340 }, { x: 1780, y: 1340 }];
let c = [`<g>`];
// Rings behind the root: a quiet "handshake" / trust-anchor motif.
for (let k = 1; k <= 5; k++)
  c.push(`<circle cx="${R.x}" cy="${R.y}" r="${60 + k * 70}" fill="none" stroke="${accent}" stroke-opacity="${0.07 - k * 0.011}" stroke-width="1" ${k % 2 ? 'stroke-dasharray="2 10"' : ''}/>`);
c.push(link(R.x, R.y + 32, I.x, I.y - 32, 0.25));
for (const l of L) c.push(link(I.x, I.y + 32, l.x, l.y - 28, 0.2));
c.push(node(R.x, R.y, 220, 64, 0.55, 'ROOT CA'));
c.push(node(I.x, I.y, 250, 64, 0.45, 'INTERMEDIATE'));
for (const l of L) c.push(node(l.x, l.y, 180, 56, 0.35, 'LEAF'));
c.push(`</g>`);
s.push(c.join('\n'));

s.push(`<rect width="${W}" height="${H}" fill="url(#vignette)"/></svg>`);
fs.writeFileSync(out, s.join('\n'));
