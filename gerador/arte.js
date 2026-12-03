'use strict';

// Arte original de cada tema, desenhada em SVG. Nada aqui usa imagens
// externas: aranha, morcego, raio, teia e cidade são gerados por código.

const { rng, r1, pt, svg, tracoAfinado, relampago } = require('./util');

/* ------------------------------------------------------------------ */
/* Emblemas                                                             */
/* ------------------------------------------------------------------ */

// Aranha estilizada, centrada em (0,0), ocupa ~x -95..95, y -122..116.
function emblemaAranha(cor) {
  const pernas = [
    [[10, -36], [32, -64], [40, -122]],
    [[15, -28], [54, -44], [92, -88]],
    [[15, -14], [58, 2], [94, 56]],
    [[10, -2], [36, 42], [44, 116]],
  ];
  let d = '';
  for (const p of pernas) {
    d += tracoAfinado(p, 12, 2.5);
    d += tracoAfinado(p.map(([x, y]) => [-x, y]), 12, 2.5);
  }
  return (
    `<g fill="${cor}">` +
    `<path d="${d}"/>` +
    `<ellipse cx="0" cy="-54" rx="11" ry="13"/>` +
    `<ellipse cx="0" cy="-24" rx="19" ry="22"/>` +
    `<path d="M0,-6C16,-6 18,20 14,44C11,62 5,76 0,84C-5,76 -11,62 -14,44C-18,20 -16,-6 0,-6Z"/>` +
    `</g>`
  );
}

// Morcego: metade direita + espelho (com sobreposição para não ficar emenda).
// Ocupa ~x -100..100, y -40..40.
const MEIO_MORCEGO =
  'M-1.2,-14L7,-31L11,-15L15,-12C34,-5 66,-7 100,-40Q92,-20 88,1Q78,-9 64,5Q52,-5 40,13Q27,3 16,24Q7,27 -1.2,40Z';
function emblemaMorcego(cor, extra = '') {
  return `<g fill="${cor}" ${extra}><path d="${MEIO_MORCEGO}"/><path d="${MEIO_MORCEGO}" transform="scale(-1,1)"/></g>`;
}

// Raio, ocupa ~x -40..46, y -110..110.
const RAIO = 'M22,-110L-40,6L0,6L-26,110L46,-18L6,-18L40,-110Z';

/* ------------------------------------------------------------------ */
/* Peças reutilizáveis                                                  */
/* ------------------------------------------------------------------ */

// Teia de aranha: raios saindo do centro e anéis que "cedem" para dentro.
function teia(rand, o) {
  const { cx, cy, raios, aneis, r0, cresc, cor, opac, larg, angIni = 0, angFim = Math.PI * 2, alcance = 6000 } = o;
  const completa = Math.abs(angFim - angIni - Math.PI * 2) < 1e-6;
  const angs = [];
  for (let i = 0; i < raios; i++) {
    const t = completa ? i / raios : i / (raios - 1);
    angs.push(angIni + (angFim - angIni) * t + (completa || (i > 0 && i < raios - 1) ? (rand() - 0.5) * 0.07 : 0));
  }
  let fios = '';
  for (const a of angs) fios += `M${r1(cx)},${r1(cy)}L${r1(cx + Math.cos(a) * alcance)},${r1(cy + Math.sin(a) * alcance)}`;
  let out = `<path d="${fios}" stroke="${cor}" stroke-opacity="${opac}" stroke-width="${larg}" fill="none"/>`;
  const segs = completa ? raios : raios - 1;
  for (let k = 0; k < aneis; k++) {
    const r = r0 * Math.pow(cresc, k);
    const pts = angs.map((a) => {
      const rr = r * (1 + (rand() - 0.5) * 0.05);
      return [cx + Math.cos(a) * rr, cy + Math.sin(a) * rr];
    });
    let d = `M${pt(pts[0])}`;
    for (let i = 0; i < segs; i++) {
      const j = (i + 1) % raios;
      let a1 = angs[i];
      let a2 = angs[j];
      if (a2 < a1) a2 += Math.PI * 2;
      const meio = (a1 + a2) / 2;
      const dist = r * Math.cos((a2 - a1) / 2) * 0.88;
      d += `Q${r1(cx + Math.cos(meio) * dist)},${r1(cy + Math.sin(meio) * dist)} ${pt(pts[j])}`;
    }
    const w = larg * (0.7 + k * 0.09);
    out += `<path d="${d}" stroke="${cor}" stroke-opacity="${opac}" stroke-width="${r1(w)}" fill="none"/>`;
  }
  return out;
}

// Silhueta de cidade com janelas acesas.
function cidade(rand, o) {
  const { largura, base, hMin, hMax, wMin, wMax, cor, corJanela, probJanela, opJanela = 1, gotico = false, escala = 1 } = o;
  let d = '';
  let jan = '';
  let x = -30;
  while (x < largura + 30) {
    const w = wMin + rand() * (wMax - wMin);
    const h = hMin + rand() * (hMax - hMin);
    const topo = base - h;
    d += `M${r1(x)},${base}V${r1(topo)}H${r1(x + w)}V${base}Z`;
    const r = rand();
    if (gotico) {
      if (r < 0.28) {
        d += `M${r1(x + w * 0.18)},${r1(topo + 1)}L${r1(x + w / 2)},${r1(topo - h * 0.32)}L${r1(x + w * 0.82)},${r1(topo + 1)}Z`;
      } else if (r < 0.5) {
        const t2 = topo - h * 0.1;
        d += `M${r1(x + w * 0.15)},${r1(topo + 1)}V${r1(t2)}H${r1(x + w * 0.85)}V${r1(topo + 1)}Z`;
        d += `M${r1(x + w * 0.3)},${r1(t2 + 1)}L${r1(x + w / 2)},${r1(t2 - h * 0.18)}L${r1(x + w * 0.7)},${r1(t2 + 1)}Z`;
      } else if (r < 0.62) {
        for (const fx of [0.02, 0.86]) {
          d += `M${r1(x + w * fx)},${r1(topo + 1)}V${r1(topo - 26 * escala)}L${r1(x + w * (fx + 0.06))},${r1(topo - 52 * escala)}L${r1(x + w * (fx + 0.12))},${r1(topo - 26 * escala)}V${r1(topo + 1)}Z`;
        }
      } else if (r < 0.72) {
        d += `M${r1(x + w / 2 - 3 * escala)},${r1(topo + 1)}V${r1(topo - 90 * escala)}H${r1(x + w / 2 + 3 * escala)}V${r1(topo + 1)}Z`;
      }
    } else if (r < 0.22) {
      d += `M${r1(x + w / 2 - 3 * escala)},${r1(topo + 1)}V${r1(topo - 70 * escala)}H${r1(x + w / 2 + 3 * escala)}V${r1(topo + 1)}Z`;
    } else if (r < 0.4) {
      d += `M${r1(x + w * 0.2)},${r1(topo + 1)}V${r1(topo - h * 0.08)}H${r1(x + w * 0.8)}V${r1(topo + 1)}Z`;
    }
    if (probJanela > 0) {
      const passoY = 30 * escala;
      const passoX = 24 * escala;
      for (let y = topo + 22 * escala; y < base - 20 * escala; y += passoY) {
        for (let xx = x + 12 * escala; xx < x + w - 18 * escala; xx += passoX) {
          if (rand() < probJanela) {
            jan += `<rect x="${r1(xx)}" y="${r1(y)}" width="${r1(9 * escala)}" height="${r1(13 * escala)}" opacity="${r1((0.4 + rand() * 0.6) * opJanela * 10) / 10}"/>`;
          }
        }
      }
    }
    x += w - 2 + (rand() < 0.25 ? rand() * 14 * escala : 0);
  }
  return `<path d="${d}" fill="${cor}"/><g fill="${corJanela}">${jan}</g>`;
}

function filtroBrilho(id, desvio) {
  return `<filter id="${id}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="${desvio}" result="b"/><feMerge><feMergeNode in="b"/><feMergeNode in="SourceGraphic"/></feMerge></filter>`;
}
function filtroDesfoque(id, desvio) {
  return `<filter id="${id}" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="${desvio}"/></filter>`;
}
function vinheta(w, h, op) {
  return (
    `<radialGradient id="vinheta" cx="${w / 2}" cy="${h / 2}" r="${Math.hypot(w, h) / 2}" gradientUnits="userSpaceOnUse">` +
    `<stop offset="0.45" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="${op}"/></radialGradient>`
  );
}

/* ------------------------------------------------------------------ */
/* Homem-Aranha                                                         */
/* ------------------------------------------------------------------ */

function aranha() {
  return {
    papelDeParede() {
      const W = 3840;
      const H = 2160;
      const rand = rng(1962);
      const cx = 2620;
      const cy = 930;
      const defs =
        `<radialGradient id="fundo" cx="${cx}" cy="${cy}" r="3100" gradientUnits="userSpaceOnUse">` +
        `<stop offset="0" stop-color="#F3343E"/><stop offset="0.17" stop-color="#C8141E"/><stop offset="0.4" stop-color="#6B0A16"/>` +
        `<stop offset="0.62" stop-color="#23154F"/><stop offset="1" stop-color="#060A22"/></radialGradient>` +
        `<pattern id="pontos" width="26" height="26" patternUnits="userSpaceOnUse"><circle cx="13" cy="13" r="5.5" fill="#000"/></pattern>` +
        `<linearGradient id="mascGrad" x1="0" y1="1" x2="0.55" y2="0.25"><stop offset="0" stop-color="#fff" stop-opacity="0.5"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>` +
        `<mask id="masc"><rect width="${W}" height="${H}" fill="url(#mascGrad)"/></mask>` +
        `<linearGradient id="mascGrad2" x1="1" y1="0" x2="0.7" y2="0.35"><stop offset="0" stop-color="#fff" stop-opacity="0.35"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient>` +
        `<mask id="masc2"><rect width="${W}" height="${H}" fill="url(#mascGrad2)"/></mask>` +
        filtroDesfoque('desfoque', 90) +
        filtroDesfoque('sombra', 18) +
        vinheta(W, H, 0.55);
      const longe = cidade(rand, { largura: W, base: H, hMin: 260, hMax: 700, wMin: 90, wMax: 230, cor: '#140F3C', corJanela: '#FFB347', probJanela: 0.06, opJanela: 0.45, escala: 1.4 });
      const perto = cidade(rand, { largura: W, base: H, hMin: 120, hMax: 430, wMin: 130, wMax: 320, cor: '#05071A', corJanela: '#FFD27A', probJanela: 0.09, opJanela: 0.75, escala: 1.5 });
      const corpo =
        `<rect width="${W}" height="${H}" fill="url(#fundo)"/>` +
        `<rect width="${W}" height="${H}" fill="url(#pontos)" mask="url(#masc)"/>` +
        `<rect width="${W}" height="${H}" fill="url(#pontos)" mask="url(#masc2)"/>` +
        teia(rand, { cx, cy, raios: 26, aneis: 15, r0: 150, cresc: 1.24, cor: '#000', opac: 0.45, larg: 2.4 }) +
        `<circle cx="${cx}" cy="${cy}" r="520" fill="#FF4A4A" opacity="0.38" filter="url(#desfoque)"/>` +
        `<g transform="translate(${cx + 14},${cy + 22}) scale(4.2)" opacity="0.55" filter="url(#sombra)">${emblemaAranha('#000')}</g>` +
        `<g transform="translate(${cx},${cy}) scale(4.2)">${emblemaAranha('#0B0B10')}</g>` +
        longe +
        perto +
        `<rect width="${W}" height="${H}" fill="url(#vinheta)"/>`;
      return svg(W, H, `<defs>${defs}</defs>${corpo}`);
    },

    barraDeTarefas() {
      const W = 3840;
      const H = 96;
      const passo = 80;
      let fios = '';
      for (let x = 0; x <= W; x += passo) fios += `M${x},0V${H}`;
      for (const y of [-18, 30, 78]) {
        for (let x = 0; x < W; x += passo) fios += `M${x},${y}Q${x + passo / 2},${y + 15} ${x + passo},${y}`;
      }
      const defs =
        `<linearGradient id="v" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#D81C25"/><stop offset="0.55" stop-color="#A80F18"/><stop offset="1" stop-color="#7A0910"/></linearGradient>` +
        `<linearGradient id="lados" x1="0" y1="0" x2="1" y2="0">` +
        `<stop offset="0" stop-color="#1E3A8A" stop-opacity="0.95"/><stop offset="0.07" stop-color="#1E3A8A" stop-opacity="0"/>` +
        `<stop offset="0.8" stop-color="#1E3A8A" stop-opacity="0"/><stop offset="0.9" stop-color="#1E3A8A" stop-opacity="0.95"/>` +
        `<stop offset="1" stop-color="#14286B" stop-opacity="1"/></linearGradient>` +
        `<linearGradient id="brilho" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0.16"/><stop offset="0.35" stop-color="#fff" stop-opacity="0"/></linearGradient>`;
      return svg(
        W,
        H,
        `<defs>${defs}</defs><rect width="${W}" height="${H}" fill="url(#v)"/><rect width="${W}" height="${H}" fill="url(#lados)"/>` +
          `<path d="${fios}" stroke="#14000A" stroke-opacity="0.5" stroke-width="2.4" fill="none"/>` +
          `<rect width="${W}" height="${H}" fill="url(#brilho)"/>`,
      );
    },

    menuIniciar() {
      const W = 1300;
      const H = 1500;
      const rand = rng(77);
      const defs =
        `<linearGradient id="f" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#0C1646"/><stop offset="0.55" stop-color="#1A0E36"/><stop offset="1" stop-color="#4E0812"/></linearGradient>` +
        `<linearGradient id="escurece" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.35"/><stop offset="0.6" stop-color="#000" stop-opacity="0.15"/><stop offset="1" stop-color="#000" stop-opacity="0.45"/></linearGradient>` +
        filtroDesfoque('d', 70);
      return svg(
        W,
        H,
        `<defs>${defs}</defs><rect width="${W}" height="${H}" fill="url(#f)"/>` +
          teia(rand, { cx: W + 20, cy: -20, raios: 13, aneis: 16, r0: 70, cresc: 1.22, cor: '#E23636', opac: 0.22, larg: 2, angIni: Math.PI / 2, angFim: Math.PI }) +
          `<circle cx="1010" cy="1130" r="300" fill="#E23636" opacity="0.18" filter="url(#d)"/>` +
          `<g transform="translate(1010,1130) scale(2.5) rotate(-12)" opacity="0.2">${emblemaAranha('#FF4A4A')}</g>` +
          cidade(rand, { largura: W, base: H, hMin: 60, hMax: 230, wMin: 60, wMax: 150, cor: '#04061A', corJanela: '#FFD27A', probJanela: 0.07, opJanela: 0.5, escala: 0.8 }) +
          `<rect width="${W}" height="${H}" fill="url(#escurece)"/>`,
      );
    },

    iniciar(estado) {
      const claro = estado === 'hover';
      const press = estado === 'pressionado';
      const rand = rng(5);
      const defs =
        `<radialGradient id="g" cx="0.38" cy="0.32" r="0.75">` +
        `<stop offset="0" stop-color="${claro ? '#FF8080' : press ? '#E03030' : '#FF5A5A'}"/>` +
        `<stop offset="0.6" stop-color="${press ? '#9E0E15' : '#D2161E'}"/>` +
        `<stop offset="1" stop-color="${press ? '#4E0509' : '#7A0610'}"/></radialGradient>` +
        `<clipPath id="c"><circle cx="64" cy="64" r="44"/></clipPath>` +
        filtroDesfoque('b', 6);
      const esc = press ? 0.92 : 1;
      const conteudo =
        (claro ? `<circle cx="64" cy="64" r="50" fill="#FF3B3B" opacity="0.7" filter="url(#b)"/>` : '') +
        `<circle cx="64" cy="64" r="44" fill="url(#g)"/>` +
        `<g clip-path="url(#c)">${teia(rand, { cx: 64, cy: 64, raios: 12, aneis: 5, r0: 9, cresc: 1.5, cor: '#1A0004', opac: 0.6, larg: 1.3 })}</g>` +
        `<circle cx="64" cy="64" r="44" fill="none" stroke="${claro ? '#FFFFFF' : '#000'}" stroke-opacity="${claro ? 0.9 : 0.45}" stroke-width="3"/>` +
        `<g transform="translate(64,66) scale(0.34)">${emblemaAranha('#0A0A0A')}</g>`;
      return svg(128, 128, `<defs>${defs}</defs><g transform="translate(64,64) scale(${esc}) translate(-64,-64)">${conteudo}</g>`);
    },
  };
}

/* ------------------------------------------------------------------ */
/* Batman                                                               */
/* ------------------------------------------------------------------ */

function batman() {
  return {
    papelDeParede() {
      const W = 3840;
      const H = 2160;
      const rand = rng(1939);
      const sx = 2700;
      const sy = 610;
      const defs =
        `<linearGradient id="ceu" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#020307"/><stop offset="0.5" stop-color="#090D18"/><stop offset="0.78" stop-color="#131B2D"/><stop offset="1" stop-color="#1D2539"/></linearGradient>` +
        `<radialGradient id="sinal" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="#FFF8D2"/><stop offset="0.45" stop-color="#FBE27C"/><stop offset="0.78" stop-color="#F2C230"/><stop offset="0.93" stop-color="#D9A400" stop-opacity="0.85"/><stop offset="1" stop-color="#D9A400" stop-opacity="0"/></radialGradient>` +
        `<linearGradient id="feixe" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#FFF2B0" stop-opacity="0.42"/><stop offset="1" stop-color="#FFF2B0" stop-opacity="0.07"/></linearGradient>` +
        `<linearGradient id="feixe2" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#DDE6FF" stop-opacity="0.12"/><stop offset="1" stop-color="#DDE6FF" stop-opacity="0"/></linearGradient>` +
        `<linearGradient id="nevoa" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2A3550" stop-opacity="0"/><stop offset="1" stop-color="#2A3550" stop-opacity="0.55"/></linearGradient>` +
        filtroDesfoque('nuvem', 50) +
        filtroDesfoque('halo', 120) +
        filtroDesfoque('feixeD', 12) +
        filtroDesfoque('leve', 0.5) +
        vinheta(W, H, 0.6);
      let nuvens = '';
      for (let i = 0; i < 16; i++) {
        nuvens += `<ellipse cx="${r1(rand() * W)}" cy="${r1(120 + rand() * 820)}" rx="${r1(300 + rand() * 650)}" ry="${r1(70 + rand() * 170)}" fill="#1C2438" opacity="${r1(0.35 + rand() * 0.35)}"/>`;
      }
      let veus = '';
      for (let i = 0; i < 7; i++) {
        veus += `<ellipse cx="${r1(sx - 700 + rand() * 1400)}" cy="${r1(sy - 300 + rand() * 600)}" rx="${r1(220 + rand() * 360)}" ry="${r1(40 + rand() * 70)}" fill="#0B0F1A" opacity="${r1(0.25 + rand() * 0.25)}"/>`;
      }
      let morcegos = '';
      for (let i = 0; i < 9; i++) {
        const mx = 1900 + rand() * 1700;
        const my = 200 + rand() * 900;
        const e = 0.12 + rand() * 0.2;
        morcegos += `<g transform="translate(${r1(mx)},${r1(my)}) rotate(${r1(-20 + rand() * 40)}) scale(${r1(e * 100) / 100})">${emblemaMorcego('#05060A')}</g>`;
      }
      let chuva = '';
      for (let i = 0; i < 650; i++) {
        const x = rand() * (W + 300);
        const y = rand() * H;
        const len = 40 + rand() * 110;
        chuva += `<line x1="${r1(x)}" y1="${r1(y)}" x2="${r1(x - len * 0.25)}" y2="${r1(y + len)}" stroke-opacity="${r1((0.05 + rand() * 0.12) * 100) / 100}" stroke-width="${r1(1.4 + rand())}"/>`;
      }
      const longe = cidade(rand, { largura: W, base: H, hMin: 380, hMax: 1050, wMin: 90, wMax: 230, cor: '#0B0F1A', corJanela: '#F5C518', probJanela: 0.04, opJanela: 0.3, gotico: true, escala: 1.4 });
      const perto = cidade(rand, { largura: W, base: H, hMin: 180, hMax: 640, wMin: 130, wMax: 320, cor: '#030407', corJanela: '#FFC94A', probJanela: 0.06, opJanela: 0.6, gotico: true, escala: 1.6 });
      const corpo =
        `<rect width="${W}" height="${H}" fill="url(#ceu)"/>` +
        `<g filter="url(#nuvem)">${nuvens}</g>` +
        `<polygon points="560,2160 640,2160 420,0 260,0" fill="url(#feixe2)" filter="url(#feixeD)"/>` +
        `<polygon points="1480,2160 1550,2160 2160,0 1960,0" fill="url(#feixe2)" filter="url(#feixeD)"/>` +
        `<polygon points="3040,2160 3120,2160 3320,520 2120,640" fill="url(#feixe)" filter="url(#feixeD)"/>` +
        `<g transform="translate(${sx},${sy}) rotate(-7)">` +
        `<ellipse rx="900" ry="560" fill="#F5C518" opacity="0.13" filter="url(#halo)"/>` +
        `<ellipse rx="600" ry="360" fill="url(#sinal)"/>` +
        `<g transform="scale(4.9)" opacity="0.93" filter="url(#leve)">${emblemaMorcego('#06070B')}</g>` +
        `</g>` +
        `<g filter="url(#nuvem)">${veus}</g>` +
        morcegos +
        longe +
        `<rect y="1500" width="${W}" height="660" fill="url(#nevoa)"/>` +
        perto +
        `<g stroke="#A9B8D8">${chuva}</g>` +
        `<rect width="${W}" height="${H}" fill="url(#vinheta)"/>`;
      return svg(W, H, `<defs>${defs}</defs>${corpo}`);
    },

    barraDeTarefas() {
      const W = 3840;
      const H = 96;
      const defs =
        `<linearGradient id="v" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1A1C23"/><stop offset="0.5" stop-color="#0D0E12"/><stop offset="1" stop-color="#050608"/></linearGradient>` +
        `<pattern id="carbono" width="12" height="12" patternUnits="userSpaceOnUse">` +
        `<rect width="6" height="6" fill="#fff" opacity="0.035"/><rect x="6" y="6" width="6" height="6" fill="#fff" opacity="0.035"/>` +
        `<rect x="6" width="6" height="6" fill="#000" opacity="0.25"/><rect y="6" width="6" height="6" fill="#000" opacity="0.25"/></pattern>` +
        `<linearGradient id="brilho" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0.08"/><stop offset="0.3" stop-color="#fff" stop-opacity="0"/></linearGradient>` +
        `<radialGradient id="luz" cx="0.5" cy="1.4" r="0.6"><stop offset="0" stop-color="#F5C518" stop-opacity="0.12"/><stop offset="1" stop-color="#F5C518" stop-opacity="0"/></radialGradient>`;
      let placas = '';
      for (let x = 320; x < W; x += 320) placas += `M${x},8V${H - 8}`;
      return svg(
        W,
        H,
        `<defs>${defs}</defs><rect width="${W}" height="${H}" fill="url(#v)"/><rect width="${W}" height="${H}" fill="url(#carbono)"/>` +
          `<rect width="${W}" height="${H}" fill="url(#luz)"/>` +
          `<path d="${placas}" stroke="#fff" stroke-opacity="0.035" stroke-width="2"/>` +
          `<rect width="${W}" height="${H}" fill="url(#brilho)"/>`,
      );
    },

    menuIniciar() {
      const W = 1300;
      const H = 1500;
      const rand = rng(39);
      const defs =
        `<linearGradient id="f" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#10131B"/><stop offset="1" stop-color="#06070A"/></linearGradient>` +
        `<radialGradient id="luz" cx="1050" cy="80" r="900" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#F5C518" stop-opacity="0.2"/><stop offset="1" stop-color="#F5C518" stop-opacity="0"/></radialGradient>` +
        `<linearGradient id="escurece" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.2"/><stop offset="1" stop-color="#000" stop-opacity="0.35"/></linearGradient>`;
      let chuva = '';
      for (let i = 0; i < 160; i++) {
        const x = rand() * (W + 100);
        const y = rand() * H;
        const len = 25 + rand() * 60;
        chuva += `<line x1="${r1(x)}" y1="${r1(y)}" x2="${r1(x - len * 0.25)}" y2="${r1(y + len)}" stroke-opacity="${r1((0.04 + rand() * 0.07) * 100) / 100}" stroke-width="1.4"/>`;
      }
      return svg(
        W,
        H,
        `<defs>${defs}</defs><rect width="${W}" height="${H}" fill="url(#f)"/><rect width="${W}" height="${H}" fill="url(#luz)"/>` +
          `<g transform="translate(650,930) scale(5.4)" opacity="0.08">${emblemaMorcego('#F5C518')}</g>` +
          cidade(rand, { largura: W, base: H, hMin: 90, hMax: 360, wMin: 50, wMax: 130, cor: '#020305', corJanela: '#F5C518', probJanela: 0.05, opJanela: 0.45, gotico: true, escala: 0.7 }) +
          `<g stroke="#A9B8D8">${chuva}</g>` +
          `<rect width="${W}" height="${H}" fill="url(#escurece)"/>`,
      );
    },

    iniciar(estado) {
      const claro = estado === 'hover';
      const press = estado === 'pressionado';
      const defs =
        `<linearGradient id="g" x1="0" y1="0" x2="0" y2="1">` +
        `<stop offset="0" stop-color="${claro ? '#FFF0A0' : press ? '#D9A800' : '#FFE066'}"/>` +
        `<stop offset="0.5" stop-color="${claro ? '#FFD84D' : press ? '#B88E00' : '#F5C518'}"/>` +
        `<stop offset="1" stop-color="${claro ? '#F5C518' : press ? '#8A6A00' : '#C99A00'}"/></linearGradient>` +
        filtroDesfoque('b', 5);
      const esc = press ? 0.55 : 0.6;
      return svg(
        128,
        128,
        `<defs>${defs}</defs>` +
          (claro ? `<g transform="translate(64,66) scale(${esc})" filter="url(#b)" opacity="0.9">${emblemaMorcego('#F5C518')}</g>` : '') +
          `<g transform="translate(64,66) scale(${esc})">${emblemaMorcego('url(#g)', 'stroke="#000" stroke-opacity="0.5" stroke-width="2.5" paint-order="stroke"')}</g>`,
      );
    },
  };
}

/* ------------------------------------------------------------------ */
/* Flash                                                                */
/* ------------------------------------------------------------------ */

function flash() {
  const ouro =
    `<linearGradient id="ouro" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFF6B0"/><stop offset="0.45" stop-color="#FFC21A"/><stop offset="1" stop-color="#E07B00"/></linearGradient>`;
  const rastro =
    `<linearGradient id="rastro" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#FFE9A8" stop-opacity="0"/><stop offset="0.7" stop-color="#FFE9A8" stop-opacity="1"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></linearGradient>`;

  function emblema(rand) {
    let arcos = '';
    for (let i = 0; i < 9; i++) {
      const a = rand() * Math.PI * 2;
      const r0 = 340;
      const r = 700 + rand() * 600;
      const p = relampago(rand, Math.cos(a) * r0, Math.sin(a) * r0, Math.cos(a) * r, Math.sin(a) * r, 160, 5);
      const pts = p.map(pt).join(' ');
      arcos += `<polyline points="${pts}" stroke="#FFF2A8" stroke-width="7" fill="none" stroke-linejoin="round" filter="url(#brilho)"/>`;
      arcos += `<polyline points="${pts}" stroke="#FFFFFF" stroke-width="2.5" fill="none" stroke-linejoin="round"/>`;
    }
    return (
      arcos +
      `<circle r="470" fill="#FFC21A" opacity="0.35" filter="url(#halo)"/>` +
      `<circle r="330" fill="url(#disco)"/>` +
      `<circle r="330" fill="none" stroke="#FFC21A" stroke-width="30"/>` +
      `<circle r="296" fill="none" stroke="#FFE680" stroke-width="5" opacity="0.8"/>` +
      `<g transform="scale(3.7)" filter="url(#brilhoRaio)"><path d="${RAIO}" fill="url(#ouro)" stroke="#4A0207" stroke-width="2.6" stroke-linejoin="round"/></g>`
    );
  }

  return {
    papelDeParede() {
      const W = 3840;
      const H = 2160;
      const rand = rng(1940);
      const cx = 2600;
      const cy = 1000;
      const defs =
        `<radialGradient id="fundo" cx="${cx}" cy="${cy}" r="3200" gradientUnits="userSpaceOnUse">` +
        `<stop offset="0" stop-color="#FF4A2E"/><stop offset="0.15" stop-color="#E01E22"/><stop offset="0.4" stop-color="#A30C16"/><stop offset="0.7" stop-color="#5A040B"/><stop offset="1" stop-color="#200105"/></radialGradient>` +
        `<radialGradient id="disco"><stop offset="0" stop-color="#B3101C"/><stop offset="1" stop-color="#5A030A"/></radialGradient>` +
        ouro +
        rastro +
        filtroBrilho('brilho', 9) +
        filtroBrilho('brilhoRaio', 4) +
        filtroDesfoque('halo', 80) +
        vinheta(W, H, 0.55);
      let raios = '';
      const n = 40;
      for (let i = 0; i < n; i += 2) {
        const a1 = (i / n) * Math.PI * 2;
        const a2 = ((i + 1) / n) * Math.PI * 2;
        raios += `M${cx},${cy}L${r1(cx + Math.cos(a1) * 4200)},${r1(cy + Math.sin(a1) * 4200)}L${r1(cx + Math.cos(a2) * 4200)},${r1(cy + Math.sin(a2) * 4200)}Z`;
      }
      let riscos = '';
      for (let i = 0; i < 260; i++) {
        const g = (rand() + rand() + rand() - 1.5) / 1.5;
        const y = cy + g * 900;
        const x = -400 + rand() * 4300;
        const len = 200 + rand() * 1300;
        const h = 2 + rand() * 5;
        riscos += `<rect x="${r1(x)}" y="${r1(y)}" width="${r1(len)}" height="${r1(h)}" rx="${r1(h / 2)}" opacity="${r1((0.1 + rand() * 0.45) * 100) / 100}"/>`;
      }
      let trilha = '';
      for (let i = 0; i < 34; i++) {
        const y = cy - 270 + rand() * 540;
        const x0 = 150 + rand() * 1500;
        const h = 4 + rand() * 9;
        trilha += `<rect x="${r1(x0)}" y="${r1(y)}" width="${r1(cx - 250 - x0)}" height="${r1(h)}" rx="${r1(h / 2)}" opacity="${r1((0.3 + rand() * 0.5) * 100) / 100}"/>`;
      }
      const corpo =
        `<rect width="${W}" height="${H}" fill="url(#fundo)"/>` +
        `<path d="${raios}" fill="#FFD54A" opacity="0.05"/>` +
        `<g transform="rotate(-10 ${cx} ${cy})" fill="url(#rastro)">${riscos}${trilha}</g>` +
        `<g transform="translate(${cx},${cy})">${emblema(rand)}</g>` +
        `<rect width="${W}" height="${H}" fill="url(#vinheta)"/>`;
      return svg(W, H, `<defs>${defs}</defs>${corpo}`);
    },

    barraDeTarefas() {
      const W = 3840;
      const H = 96;
      const rand = rng(7);
      const defs =
        `<linearGradient id="v" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#CC1420"/><stop offset="0.55" stop-color="#9E0B16"/><stop offset="1" stop-color="#66040C"/></linearGradient>` +
        rastro +
        `<linearGradient id="brilho" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0.16"/><stop offset="0.35" stop-color="#fff" stop-opacity="0"/></linearGradient>`;
      let riscos = '';
      for (let i = 0; i < 130; i++) {
        const y = 6 + rand() * (H - 12);
        const x = rand() * W;
        const len = 120 + rand() * 900;
        const h = 1.2 + rand() * 2.2;
        riscos += `<rect x="${r1(x - len)}" y="${r1(y)}" width="${r1(len)}" height="${r1(h)}" rx="${r1(h / 2)}" opacity="${r1((0.12 + rand() * 0.4) * 100) / 100}"/>`;
      }
      let raios = '';
      for (const x of [140, 3700]) {
        const p = relampago(rand, x, 8, x + 30, 88, 40, 4);
        raios += `<polyline points="${p.map(pt).join(' ')}" stroke="#FFE680" stroke-width="2.5" fill="none" opacity="0.5"/>`;
      }
      return svg(
        W,
        H,
        `<defs>${defs}</defs><rect width="${W}" height="${H}" fill="url(#v)"/><g fill="url(#rastro)">${riscos}</g>${raios}` +
          `<rect width="${W}" height="${H}" fill="url(#brilho)"/>`,
      );
    },

    menuIniciar() {
      const W = 1300;
      const H = 1500;
      const rand = rng(40);
      const defs =
        `<radialGradient id="f" cx="1040" cy="260" r="1500" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="#7A0610"/><stop offset="0.5" stop-color="#2E0207"/><stop offset="1" stop-color="#120103"/></radialGradient>` +
        rastro +
        filtroDesfoque('d', 60) +
        `<linearGradient id="escurece" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#000" stop-opacity="0.25"/><stop offset="1" stop-color="#000" stop-opacity="0.4"/></linearGradient>`;
      let riscos = '';
      for (let i = 0; i < 90; i++) {
        const y = rand() * H;
        const x = rand() * W;
        const len = 150 + rand() * 700;
        const h = 1.5 + rand() * 3.5;
        riscos += `<rect x="${r1(x - len)}" y="${r1(y)}" width="${r1(len)}" height="${r1(h)}" rx="${r1(h / 2)}" opacity="${r1((0.06 + rand() * 0.2) * 100) / 100}"/>`;
      }
      return svg(
        W,
        H,
        `<defs>${defs}</defs><rect width="${W}" height="${H}" fill="url(#f)"/>` +
          `<g transform="rotate(-18 650 750)" fill="url(#rastro)">${riscos}</g>` +
          `<circle cx="1000" cy="1120" r="280" fill="#FFC21A" opacity="0.12" filter="url(#d)"/>` +
          `<circle cx="1000" cy="1120" r="250" fill="none" stroke="#FFC21A" stroke-width="18" opacity="0.14"/>` +
          `<g transform="translate(1000,1120) scale(2.8)" opacity="0.16"><path d="${RAIO}" fill="#FFC21A"/></g>` +
          `<rect width="${W}" height="${H}" fill="url(#escurece)"/>`,
      );
    },

    iniciar(estado) {
      const claro = estado === 'hover';
      const press = estado === 'pressionado';
      const defs =
        `<radialGradient id="disco"><stop offset="0" stop-color="${press ? '#8A0A14' : claro ? '#E0202C' : '#B3101C'}"/><stop offset="1" stop-color="${press ? '#3A0207' : '#5A030A'}"/></radialGradient>` +
        ouro +
        filtroDesfoque('b', 5);
      const esc = press ? 0.92 : 1;
      return svg(
        128,
        128,
        `<defs>${defs}</defs><g transform="translate(64,64) scale(${esc})">` +
          (claro ? `<circle r="48" fill="#FFC21A" opacity="0.75" filter="url(#b)"/>` : '') +
          `<circle r="40" fill="url(#disco)"/>` +
          `<circle r="40" fill="none" stroke="${claro ? '#FFE680' : '#FFC21A'}" stroke-width="6"/>` +
          `<g transform="scale(0.46)"><path d="${RAIO}" fill="url(#ouro)" stroke="#4A0207" stroke-width="6" stroke-linejoin="round"/></g>` +
          `</g>`,
      );
    },
  };
}

const desenhistas = { 'homem-aranha': aranha, batman, flash };

// Devolve { nomeDoArquivo: { svg, largura, altura } } para um tema.
function gerarArte(tema) {
  const d = desenhistas[tema.id]();
  return {
    'papel-de-parede': { svg: d.papelDeParede(), largura: 3840, altura: 2160 },
    'barra-de-tarefas': { svg: d.barraDeTarefas(), largura: 3840, altura: 96 },
    'menu-iniciar': { svg: d.menuIniciar(), largura: 1300, altura: 1500 },
    iniciar: { svg: d.iniciar('normal'), largura: 128, altura: 128 },
    'iniciar-hover': { svg: d.iniciar('hover'), largura: 128, altura: 128 },
    'iniciar-pressionado': { svg: d.iniciar('pressionado'), largura: 128, altura: 128 },
  };
}

module.exports = { gerarArte };
