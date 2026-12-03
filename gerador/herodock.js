'use strict';

// Tema do HeroDock (a dock e o menu Iniciar próprios): um ResourceDictionary WPF
// com as cores do herói + as imagens já geradas para a fase do Windhawk.

const fs = require('fs');
const path = require('path');

// "#AARRGGBB" com outro alfa.
function alfa(cor, a) {
  return `#${a}${cor.slice(3)}`;
}

function esc(s) {
  return s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

function temaXaml(t) {
  const c = t.cores;
  const f = t.fontes;
  return `<?xml version="1.0" encoding="utf-8"?>
<!-- Gerado por gerar.js a partir de gerador/temas.js: edite lá e rode "node gerar.js". -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:sys="clr-namespace:System;assembly=mscorlib">
  <sys:String x:Key="Tema.Nome">${esc(t.nome)}</sys:String>
  <sys:String x:Key="Tema.FrasePesquisa">${esc(t.frasePesquisa)}</sys:String>

  <SolidColorBrush x:Key="Cor.Texto" Color="${c.texto}"/>
  <SolidColorBrush x:Key="Cor.TextoSuave" Color="${c.textoSuave}"/>
  <SolidColorBrush x:Key="Cor.Destaque" Color="${c.destaque}"/>
  <SolidColorBrush x:Key="Cor.Indicador" Color="${c.indicador}"/>
  <SolidColorBrush x:Key="Cor.IndicadorAtivo" Color="${c.indicadorAtivo}"/>
  <SolidColorBrush x:Key="Cor.Alerta" Color="${c.alerta}"/>
  <SolidColorBrush x:Key="Cor.Hover" Color="${c.hover}"/>
  <SolidColorBrush x:Key="Cor.Ativo" Color="${c.ativo1}"/>
  <SolidColorBrush x:Key="Cor.Cartao" Color="${c.cartao}"/>

  <BitmapImage x:Key="Img.Iniciar" UriSource="iniciar.png" CacheOption="OnLoad"/>
  <BitmapImage x:Key="Img.IniciarHover" UriSource="iniciar-hover.png" CacheOption="OnLoad"/>
  <BitmapImage x:Key="Img.Textura" UriSource="textura.png" CacheOption="OnLoad"/>
  <BitmapImage x:Key="Img.Menu" UriSource="menu.png" CacheOption="OnLoad"/>

  <!-- Dock: vidro fumê com a textura do herói por cima -->
  <LinearGradientBrush x:Key="Dock.Fundo" StartPoint="0,0" EndPoint="0,1">
    <GradientStop Color="${alfa(c.painel2, 'B8')}" Offset="0"/>
    <GradientStop Color="${alfa(c.painel1, 'D9')}" Offset="1"/>
  </LinearGradientBrush>
  <ImageBrush x:Key="Dock.Textura" ImageSource="{StaticResource Img.Textura}" Stretch="UniformToFill" Opacity="0.42"/>
  <LinearGradientBrush x:Key="Dock.Brilho" StartPoint="0,0" EndPoint="0,1">
    <GradientStop Color="#33FFFFFF" Offset="0"/>
    <GradientStop Color="#00FFFFFF" Offset="0.5"/>
  </LinearGradientBrush>
  <LinearGradientBrush x:Key="Borda" StartPoint="0,0" EndPoint="1,1">
    <GradientStop Color="${c.borda1}" Offset="0"/>
    <GradientStop Color="${c.borda2}" Offset="1"/>
  </LinearGradientBrush>

  <!-- Menu Iniciar -->
  <LinearGradientBrush x:Key="Menu.Fundo" StartPoint="0,0" EndPoint="0,1">
    <GradientStop Color="${alfa(c.painel1, 'F2')}" Offset="0"/>
    <GradientStop Color="${alfa(c.painel2, 'F2')}" Offset="1"/>
  </LinearGradientBrush>
  <ImageBrush x:Key="Menu.Arte" ImageSource="{StaticResource Img.Menu}" Stretch="UniformToFill" Opacity="0.5"/>
  <SolidColorBrush x:Key="Menu.Caixa" Color="${c.caixa}"/>
  <SolidColorBrush x:Key="Menu.Rodape" Color="#66000000"/>

  <!-- Prévia das janelas e menus de contexto (opacos) -->
  <SolidColorBrush x:Key="Previa.Fundo" Color="${alfa(c.painel1, 'FF')}"/>

  <FontFamily x:Key="Fonte.Relogio">${esc(f.relogio)}</FontFamily>
  <FontWeight x:Key="Fonte.Relogio.Peso">${f.pesoRelogio}</FontWeight>
  <FontStyle x:Key="Fonte.Relogio.Estilo">${f.estiloRelogio}</FontStyle>
</ResourceDictionary>
`;
}

// Escreve herodock/temas/<id>/ (tema.xaml + imagens).
function exportar(t, pastaAssets, raiz) {
  const dir = path.join(raiz, 'herodock', 'temas', t.id);
  fs.mkdirSync(dir, { recursive: true });
  fs.writeFileSync(path.join(dir, 'tema.xaml'), temaXaml(t));
  const copias = {
    'iniciar.png': 'iniciar.png',
    'iniciar-hover.png': 'iniciar-hover.png',
    'barra-de-tarefas.png': 'textura.png',
    'menu-iniciar.png': 'menu.png',
  };
  for (const [de, para] of Object.entries(copias)) {
    const origem = path.join(pastaAssets, de);
    if (fs.existsSync(origem)) fs.copyFileSync(origem, path.join(dir, para));
  }
  return dir;
}

module.exports = { temaXaml, exportar };
