#!/usr/bin/env node
'use strict';

// Gera os temas em temas/<id>/:
//   assets/        imagens (papel de parede 4K, botão Iniciar, barra, menu)
//   assets/svg/    fontes vetoriais das imagens
//   windhawk/      configurações para colar nos mods do Windhawk
//   <Nome>.theme   tema do Windows (papel de parede, cor de destaque, modo escuro)
//   previa.png     prévia ilustrativa
// e herodock/temas/<id>/ (tema da dock e do menu Iniciar próprios do HeroDock).
//
// Uso:
//   node gerar.js                 gera tudo
//   node gerar.js batman          gera só um tema
//   node gerar.js --sem-imagens   só refaz YAML e .theme (ex.: depois de mover a pasta)

const fs = require('fs');
const path = require('path');
const temas = require('./gerador/temas');
const { gerarArte } = require('./gerador/arte');
const windhawk = require('./gerador/windhawk');
const { arquivoTheme } = require('./gerador/windows-theme');
const { htmlPrevia } = require('./gerador/previa');
const render = require('./gerador/render');
const herodock = require('./gerador/herodock');

const args = process.argv.slice(2);
const semImagens = args.includes('--sem-imagens');
const filtro = args.filter((a) => !a.startsWith('--'));
const escolhidos = filtro.length ? temas.filter((t) => filtro.includes(t.id)) : temas;
if (!escolhidos.length) {
  console.error(`Tema desconhecido. Opções: ${temas.map((t) => t.id).join(', ')}`);
  process.exit(1);
}

const RAIZ = __dirname;

for (const t of escolhidos) {
  const dir = path.join(RAIZ, 'temas', t.id);
  const assets = path.join(dir, 'assets');
  const svgs = path.join(assets, 'svg');
  const wh = path.join(dir, 'windhawk');
  for (const d of [assets, svgs, wh]) fs.mkdirSync(d, { recursive: true });

  console.log(`\n== ${t.nome}`);

  if (!semImagens) {
    for (const [nome, arte] of Object.entries(gerarArte(t))) {
      fs.writeFileSync(path.join(svgs, `${nome}.svg`), arte.svg);
      const png = path.join(assets, `${nome}.png`);
      render.renderizarSvg(arte.svg, png, arte.largura, arte.altura);
      console.log(`   imagem   assets/${nome}.png (${(fs.statSync(png).size / 1024).toFixed(0)} KB)`);
    }
  }

  const arquivos = {
    '1-barra-de-tarefas.yaml': windhawk.barraDeTarefas(t, assets),
    '2-menu-iniciar.yaml': windhawk.menuIniciar(t, assets),
    '3-central-de-notificacoes.yaml': windhawk.centralDeNotificacoes(t),
  };
  for (const [nome, conteudo] of Object.entries(arquivos)) {
    fs.writeFileSync(path.join(wh, nome), conteudo);
    console.log(`   windhawk windhawk/${nome}`);
  }

  const theme = path.join(dir, `${t.nome}.theme`);
  fs.writeFileSync(theme, arquivoTheme(t, path.join(assets, 'papel-de-parede.png')));
  console.log(`   windows  ${t.nome}.theme`);

  herodock.exportar(t, assets, RAIZ);
  console.log(`   herodock herodock/temas/${t.id}/tema.xaml`);

  if (!semImagens) {
    const html = path.join(render.temp, `previa-${t.id}.html`);
    fs.writeFileSync(html, htmlPrevia(t, assets));
    render.renderizarHtml(html, path.join(dir, 'previa.png'), 1920, 1080);
    console.log('   prévia   previa.png');
  }
}

render.limpar();
console.log('\nPronto. Para instalar, rode instalar.bat (ou veja o README.md).');
