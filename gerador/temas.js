'use strict';

// Paletas e textos de cada tema. As cores estão no formato #AARRGGBB
// (AA = opacidade: FF opaco, 00 transparente), que é o formato do XAML.
// Depois de mudar algo aqui, rode "node gerar.js" de novo.

module.exports = [
  {
    id: 'homem-aranha',
    nome: 'Homem-Aranha',
    semente: 1962,
    corWindows: 'D2161E', // cor de destaque do Windows (RRGGBB)
    cursorPreto: false,
    cores: {
      principal: '#FFD2161E', // vermelho do traje
      escura: '#FF6B0710',
      secundaria: '#FF1E3A8A', // azul do traje
      secundariaEscura: '#FF0B1640',
      destaque: '#FFFF3B3B',
      indicador: '#B3FFFFFF', // indicador de app aberto
      indicadorAtivo: '#FF5AB0FF', // indicador do app em foco
      texto: '#FFFFFFFF',
      textoSuave: '#FFE3E7FF',
      painel1: '#F20B1640', // gradiente dos painéis e menus
      painel2: '#F24A0810',
      borda1: '#FFE23636', // gradiente das bordas
      borda2: '#FF2F5BD6',
      hover: '#33FFFFFF',
      ativo1: '#4DFFFFFF',
      ativo2: '#14FFFFFF',
      alerta: '#FFFFC400',
      cartao: '#B30A1030', // fundo de cada notificação
      caixa: '#D90A1030', // caixa de pesquisa
    },
    fontes: { relogio: 'Segoe UI', pesoRelogio: 'Black', estiloRelogio: 'Normal', pesoData: 'SemiBold' },
    frasePesquisa: 'Com grandes poderes... vem uma grande pesquisa',
  },
  {
    id: 'batman',
    nome: 'Batman',
    semente: 1939,
    corWindows: 'F5C518',
    cursorPreto: true,
    cores: {
      principal: '#FF1A1D24', // grafite
      escura: '#FF07080B',
      secundaria: '#FF2A2F3A',
      secundariaEscura: '#FF0E1015',
      destaque: '#FFF5C518', // amarelo do sinal
      indicador: '#99F5C518',
      indicadorAtivo: '#FFFFD84D',
      texto: '#FFF2F2F2',
      textoSuave: '#FFB8BCC6',
      painel1: '#F50B0C10',
      painel2: '#F51A1D24',
      borda1: '#FFF5C518',
      borda2: '#FF7A6000',
      hover: '#26F5C518',
      ativo1: '#40F5C518',
      ativo2: '#0FF5C518',
      alerta: '#FFE53935',
      cartao: '#B314161C',
      caixa: '#E60A0B0F',
    },
    fontes: { relogio: 'Bahnschrift', pesoRelogio: 'SemiBold', estiloRelogio: 'Normal', pesoData: 'Normal' },
    frasePesquisa: 'O que Gotham precisa encontrar?',
  },
  {
    id: 'flash',
    nome: 'Flash',
    semente: 1940,
    corWindows: 'FFC21A',
    cursorPreto: false,
    cores: {
      principal: '#FFC8101E', // vermelho
      escura: '#FF5E040C',
      secundaria: '#FFFFC21A', // dourado do raio
      secundariaEscura: '#FF7A4A00',
      destaque: '#FFFFC21A',
      indicador: '#B3FFE066',
      indicadorAtivo: '#FFFFD233',
      texto: '#FFFFFFFF',
      textoSuave: '#FFFFE9B0',
      painel1: '#F23D0308',
      painel2: '#F27A0610',
      borda1: '#FFFFC21A',
      borda2: '#FFFF6A00',
      hover: '#33FFD233',
      ativo1: '#4DFFD233',
      ativo2: '#14FFD233',
      alerta: '#FFFFFFFF',
      cartao: '#B32A0206',
      caixa: '#E62A0206',
    },
    fontes: { relogio: 'Bahnschrift', pesoRelogio: 'Bold', estiloRelogio: 'Italic', pesoData: 'SemiBold' },
    frasePesquisa: 'Pesquise na velocidade da luz',
  },
];
