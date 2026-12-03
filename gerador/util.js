'use strict';

// Gerador pseudoaleatório com semente: a mesma semente sempre gera a mesma arte.
function rng(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6d2b79f5) | 0;
    let t = Math.imul(a ^ (a >>> 15), 1 | a);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

// Arredonda para 1 casa decimal (deixa o SVG menor).
const r1 = (n) => Math.round(n * 10) / 10;

const pt = ([x, y]) => `${r1(x)},${r1(y)}`;

function svg(w, h, conteudo, extraAttrs = '') {
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}" ${extraAttrs}>${conteudo}</svg>`;
}

// Polígono de um traço que afina da base (w0) até a ponta (w1).
function tracoAfinado(pts, w0, w1) {
  const n = pts.length;
  const acum = [0];
  for (let i = 1; i < n; i++) {
    acum.push(acum[i - 1] + Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]));
  }
  const total = acum[n - 1];
  const esq = [];
  const dir = [];
  for (let i = 0; i < n; i++) {
    const meia = (w0 + (w1 - w0) * (acum[i] / total)) / 2;
    let dx;
    let dy;
    if (i === 0) {
      dx = pts[1][0] - pts[0][0];
      dy = pts[1][1] - pts[0][1];
    } else if (i === n - 1) {
      dx = pts[i][0] - pts[i - 1][0];
      dy = pts[i][1] - pts[i - 1][1];
    } else {
      const l1 = Math.hypot(pts[i][0] - pts[i - 1][0], pts[i][1] - pts[i - 1][1]);
      const l2 = Math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]);
      dx = (pts[i][0] - pts[i - 1][0]) / l1 + (pts[i + 1][0] - pts[i][0]) / l2;
      dy = (pts[i][1] - pts[i - 1][1]) / l1 + (pts[i + 1][1] - pts[i][1]) / l2;
    }
    const len = Math.hypot(dx, dy) || 1;
    const nx = -dy / len;
    const ny = dx / len;
    esq.push([pts[i][0] + nx * meia, pts[i][1] + ny * meia]);
    dir.push([pts[i][0] - nx * meia, pts[i][1] - ny * meia]);
  }
  return `M${esq.map(pt).join('L')}L${dir.reverse().map(pt).join('L')}Z`;
}

// Raio (relâmpago) por deslocamento do ponto médio, perpendicular ao segmento.
function relampago(rand, x1, y1, x2, y2, desloc, nivel) {
  if (nivel === 0) return [[x1, y1], [x2, y2]];
  const len = Math.hypot(x2 - x1, y2 - y1) || 1;
  const nx = -(y2 - y1) / len;
  const ny = (x2 - x1) / len;
  const d = (rand() - 0.5) * desloc;
  const mx = (x1 + x2) / 2 + nx * d;
  const my = (y1 + y2) / 2 + ny * d;
  const a = relampago(rand, x1, y1, mx, my, desloc / 2, nivel - 1);
  const b = relampago(rand, mx, my, x2, y2, desloc / 2, nivel - 1);
  return a.concat(b.slice(1));
}

module.exports = { rng, r1, pt, svg, tracoAfinado, relampago };
