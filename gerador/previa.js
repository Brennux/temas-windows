'use strict';

// Prévia ILUSTRATIVA (1920x1080) de como o tema fica: papel de parede,
// barra de tarefas, menu Iniciar e configurações rápidas. É uma simulação
// em HTML feita com as mesmas cores e imagens do tema, não um print real.

const { pathToFileURL } = require('url');
const path = require('path');

// #AARRGGBB -> rgba() do CSS
function css(argb) {
  const h = argb.replace('#', '');
  const a = parseInt(h.slice(0, 2), 16) / 255;
  const r = parseInt(h.slice(2, 4), 16);
  const g = parseInt(h.slice(4, 6), 16);
  const b = parseInt(h.slice(6, 8), 16);
  return `rgba(${r},${g},${b},${Math.round(a * 100) / 100})`;
}

function claro(rrggbb) {
  const r = parseInt(rrggbb.slice(0, 2), 16);
  const g = parseInt(rrggbb.slice(2, 4), 16);
  const b = parseInt(rrggbb.slice(4, 6), 16);
  return 0.299 * r + 0.587 * g + 0.114 * b > 150;
}

const APPS = [
  ['Navegador', '#1E88E5'], ['Arquivos', '#F9A825'], ['E-mail', '#1565C0'], ['Calendário', '#3949AB'],
  ['Loja', '#5E35B1'], ['Fotos', '#00897B'], ['Configurações', '#546E7A'], ['Música', '#D81B60'],
  ['Vídeos', '#6D4C41'], ['Calculadora', '#37474F'], ['Notas', '#0277BD'], ['Terminal', '#263238'],
  ['Câmera', '#455A64'], ['Relógio', '#00838F'], ['Mapas', '#2E7D32'], ['Clima', '#F57C00'],
  ['Paint', '#8E24AA'], ['Jogos', '#43A047'],
];

function icone(cor, tam = 32) {
  return `<div style="width:${tam}px;height:${tam}px;border-radius:${tam / 4}px;background:linear-gradient(160deg,${cor},rgba(0,0,0,.35)),${cor};box-shadow:inset 0 1px 0 rgba(255,255,255,.25)"></div>`;
}

function htmlPrevia(t, pastaAssets) {
  const c = t.cores;
  const url = (arq) => pathToFileURL(path.join(pastaAssets, arq)).href;
  const borda = `linear-gradient(135deg,${css(c.borda1)},${css(c.borda2)})`;
  const painel = `linear-gradient(135deg,${css(c.painel1)},${css(c.painel2)})`;
  const corAcento = `#${t.corWindows}`;
  const textoAcento = claro(t.corWindows) ? '#000' : '#fff';
  const fonteRelogio = `font-family:'${t.fontes.relogio}';font-weight:${{ Black: 900, Bold: 700, SemiBold: 600, Normal: 400 }[t.fontes.pesoRelogio]};font-style:${t.fontes.estiloRelogio.toLowerCase()}`;

  const blocos = APPS.map(
    ([nome, cor]) =>
      `<div style="display:flex;flex-direction:column;align-items:center;gap:8px;width:96px">${icone(cor)}<span style="font-size:12px;color:${css(c.texto)};white-space:nowrap">${nome}</span></div>`,
  ).join('');

  const recomendados = ['Relatório.docx', 'Fotos da viagem', 'Planilha 2026.xlsx', 'Apresentação.pptx', 'Notas.txt', 'Captura de tela.png']
    .map(
      (n, i) =>
        `<div style="display:flex;gap:12px;align-items:center;width:230px">${icone(APPS[i + 4][1], 30)}<div><div style="font-size:12px;color:${css(c.texto)}">${n}</div><div style="font-size:11px;color:${css(c.textoSuave)};opacity:.8">Recente</div></div></div>`,
    )
    .join('');

  const blocosRapidos = [['Wi-Fi', 1], ['Bluetooth', 1], ['Modo avião', 0], ['Economia', 0], ['Foco', 1], ['Acessib.', 0]]
    .map(
      ([n, on]) =>
        `<div style="display:flex;flex-direction:column;align-items:center;gap:8px;width:96px"><div style="width:96px;height:48px;border-radius:6px;display:flex;align-items:center;justify-content:center;font-size:16px;color:${on ? textoAcento : css(c.texto)};background:${on ? corAcento : 'rgba(255,255,255,.08)'};border:1px solid rgba(255,255,255,.08)">&#x25C9;</div><span style="font-size:12px;color:${css(c.texto)}">${n}</span></div>`,
    )
    .join('');

  const slider = (v) =>
    `<div style="position:relative;height:4px;border-radius:2px;background:rgba(255,255,255,.35);margin:22px 8px">` +
    `<div style="position:absolute;left:0;top:0;height:4px;width:${v}%;border-radius:2px;background:${css(c.indicadorAtivo)}"></div>` +
    `<div style="position:absolute;left:calc(${v}% - 10px);top:-8px;width:20px;height:20px;border-radius:50%;background:#2a2a2a;border:5px solid ${css(c.indicadorAtivo)};box-sizing:border-box"></div></div>`;

  const appsBarra = ['#1E88E5', '#F9A825', '#D81B60', '#5E35B1', '#263238']
    .map(
      (cor, i) =>
        `<div style="position:relative;width:40px;height:40px;border-radius:8px;display:flex;align-items:center;justify-content:center;${i === 0 ? `background:linear-gradient(${css(c.ativo1)},${css(c.ativo2)})` : ''}">${icone(cor, 24)}` +
        `${i < 3 ? `<div style="position:absolute;bottom:2px;left:50%;transform:translateX(-50%);height:3px;border-radius:2px;width:${i === 0 ? 20 : 6}px;background:${css(i === 0 ? c.indicadorAtivo : c.indicador)}"></div>` : ''}</div>`,
    )
    .join('');

  return `<!DOCTYPE html><html><head><meta charset="utf-8"><style>
  *{box-sizing:border-box} html,body{margin:0;width:1920px;height:1080px;overflow:hidden;font-family:'Segoe UI',sans-serif}
  .moldura{padding:2px;background:${borda};border-radius:12px;box-shadow:0 20px 60px rgba(0,0,0,.6)}
  </style></head><body style="position:relative;background:url('${url('papel-de-parede.png')}') center/cover">

  <div class="moldura" style="position:absolute;left:639px;top:246px;width:642px;height:726px">
    <div style="position:relative;width:100%;height:100%;border-radius:10px;overflow:hidden;background:url('${url('menu-iniciar.png')}') center/cover">
      <div style="margin:32px 32px 0;padding:1.5px;border-radius:18px;background:${borda}"><div style="height:33px;border-radius:17px;background:${css(c.caixa)};display:flex;align-items:center;padding:0 16px;gap:10px;color:${css(c.textoSuave)};font-size:13px">
        <span style="font-size:15px">&#x2315;</span>${t.frasePesquisa}</div></div>
      <div style="display:flex;justify-content:space-between;align-items:center;margin:26px 56px 14px"><b style="color:${css(c.destaque)};font-size:14px">Fixado</b>
        <span style="font-size:12px;color:${css(c.texto)};background:rgba(255,255,255,.08);padding:4px 10px;border-radius:4px">Todos os aplicativos &rsaquo;</span></div>
      <div style="display:flex;flex-wrap:wrap;gap:22px 0;margin:0 30px">${blocos}</div>
      <div style="margin:34px 56px 14px"><b style="color:${css(c.texto)};font-size:14px">Recomendado</b></div>
      <div style="display:flex;flex-wrap:wrap;gap:18px 30px;margin:0 56px">${recomendados}</div>
      <div style="position:absolute;left:0;right:0;bottom:0;height:64px;background:${css(c.cartao)};border-top:1px solid ${css(c.borda1)};display:flex;align-items:center;justify-content:space-between;padding:0 56px">
        <div style="display:flex;align-items:center;gap:12px;color:${css(c.texto)};font-size:12px"><div style="width:32px;height:32px;border-radius:50%;background:${borda}"></div>Usuário</div>
        <svg width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="${css(c.destaque)}" stroke-width="1.8" stroke-linecap="round"><path d="M10 2v7"/><path d="M5.5 5a7 7 0 1 0 9 0"/></svg>
      </div>
    </div>
  </div>

  <div class="moldura" style="position:absolute;right:12px;bottom:60px;width:362px">
    <div style="border-radius:10px;background:${painel};padding:20px 12px 0;overflow:hidden">
      <div style="display:flex;flex-wrap:wrap;gap:14px 12px;justify-content:center">${blocosRapidos}</div>
      ${slider(65)}${slider(40)}
      <div style="margin:4px -12px 0;height:48px;background:${css(c.cartao)};display:flex;align-items:center;justify-content:space-between;padding:0 20px;color:${css(c.texto)};font-size:12px"><span>&#x1F50B; 87%</span><span style="color:${css(c.destaque)}">&#x2699;</span></div>
    </div>
  </div>

  <div style="position:absolute;left:0;bottom:0;width:1920px;height:48px;background:url('${url('barra-de-tarefas.png')}') left center/1920px 48px">
    <div style="position:absolute;top:0;left:0;right:0;height:1px;background:linear-gradient(90deg,${css(c.borda1)},${css(c.borda2)})"></div>
    <div style="position:absolute;left:50%;top:4px;transform:translateX(-50%);display:flex;gap:4px;align-items:center">
      <div style="width:40px;height:40px;background:url('${url('iniciar.png')}') center/contain no-repeat"></div>
      ${appsBarra}
    </div>
    <div style="position:absolute;right:14px;top:0;height:48px;display:flex;align-items:center;gap:14px;color:${css(c.texto)}">
      <span style="font-size:12px">&#x2303;</span><span style="font-size:13px">&#x1F4F6; &#x1F50A; &#x1F50B;</span>
      <div style="text-align:right;line-height:1.25"><div style="font-size:12px;${fonteRelogio};color:${css(c.texto)}">19:42</div><div style="font-size:12px;${fonteRelogio.replace(/font-weight:\d+/, 'font-weight:' + { Normal: 400, SemiBold: 600 }[t.fontes.pesoData])};color:${css(c.textoSuave)}">03/12/2026</div></div>
    </div>
  </div>
  <div style="position:absolute;left:24px;bottom:64px;color:rgba(255,255,255,.55);font-size:13px;text-shadow:0 1px 2px #000">Prévia ilustrativa do tema ${t.nome} — o resultado real depende da versão do Windows</div>
  </body></html>`;
}

module.exports = { htmlPrevia };
