'use strict';

// Converte HTML/SVG em PNG usando o Microsoft Edge (já vem no Windows 11)
// em modo headless. Fundo transparente é preservado.

const fs = require('fs');
const os = require('os');
const path = require('path');
const { execFileSync } = require('child_process');
const { pathToFileURL } = require('url');

const CANDIDATOS = [
  'C:\\Program Files (x86)\\Microsoft\\Edge\\Application\\msedge.exe',
  'C:\\Program Files\\Microsoft\\Edge\\Application\\msedge.exe',
  'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe',
  'C:\\Program Files (x86)\\Google\\Chrome\\Application\\chrome.exe',
];

function acharNavegador() {
  const achado = CANDIDATOS.find((c) => fs.existsSync(c));
  if (!achado) throw new Error('Microsoft Edge (ou Chrome) não encontrado. Ele é usado para gerar as imagens.');
  return achado;
}

const temp = fs.mkdtempSync(path.join(os.tmpdir(), 'temas-herois-'));
const perfil = path.join(temp, 'perfil');

function renderizarHtml(arquivoHtml, saidaPng, largura, altura) {
  execFileSync(
    acharNavegador(),
    [
      '--headless=new',
      '--disable-gpu',
      '--hide-scrollbars',
      '--no-first-run',
      '--allow-file-access-from-files',
      '--force-device-scale-factor=1',
      '--default-background-color=00000000',
      `--window-size=${largura},${altura}`,
      `--user-data-dir=${perfil}`,
      `--screenshot=${saidaPng}`,
      pathToFileURL(arquivoHtml).href,
    ],
    { stdio: 'pipe', timeout: 120000 },
  );
  if (!fs.existsSync(saidaPng)) throw new Error(`Falha ao gerar ${saidaPng}`);
}

function renderizarSvg(svg, saidaPng, largura, altura) {
  const html = path.join(temp, `${path.basename(saidaPng, '.png')}-${Date.now()}.html`);
  fs.writeFileSync(
    html,
    `<!DOCTYPE html><html><head><meta charset="utf-8"><style>html,body{margin:0;padding:0;background:transparent;overflow:hidden}svg{display:block}</style></head><body>${svg}</body></html>`,
  );
  renderizarHtml(html, saidaPng, largura, altura);
}

function limpar() {
  try {
    fs.rmSync(temp, { recursive: true, force: true });
  } catch {
    // O Edge às vezes ainda segura arquivos do perfil por alguns segundos.
  }
}

module.exports = { renderizarSvg, renderizarHtml, limpar, temp };
