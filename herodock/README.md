# HeroDock

Dock e menu Iniciar próprios, com os temas do **Homem-Aranha**, **Batman** e **Flash**.
Substitui a barra de tarefas do Windows e **não precisa do Windhawk** nem de nada instalado:
é um programa só, feito em C# com o .NET Framework que já vem no Windows 10/11.

| Homem-Aranha | Batman | Flash |
| --- | --- | --- |
| ![Homem-Aranha](previas/homem-aranha.png) | ![Batman](previas/batman.png) | ![Flash](previas/flash.png) |

## O que tem

- **Dock** de vidro fumê com a textura do herói, centralizada no pé da tela
  - zoom nos ícones ao passar o mouse, como no macOS, e nome do app em cima do ícone
  - apps fixados e apps abertos, separados por um traço
  - indicador embaixo de cada ícone: app aberto, app em foco (mais largo) e app pedindo atenção (cor de alerta)
  - o ícone pula enquanto o app está abrindo
  - **uma dock por monitor**
  - some sozinha quando um app entra em tela cheia (vídeo, jogo, apresentação)
- **Prévia ao vivo das janelas**: pare o mouse sobre um app aberto e aparecem miniaturas reais
  das janelas, com botão de fechar
- **Clique num ícone**:

  | Situação | O que acontece |
  | --- | --- |
  | App fechado | abre o app |
  | Uma janela | traz para a frente, ou minimiza se ela já está na frente |
  | Várias janelas | alterna entre elas |
  | Botão do meio | abre uma nova janela |
  | Botão direito | fixar ou desafixar, mover, fixar no Iniciar, fechar janelas |
- **Menu Iniciar** próprio, aberto pelo botão do herói na dock **ou pela tecla Windows**
  - pesquisa de apps, de arquivos (índice de pesquisa do Windows) e na web, com a frase do herói
    na caixa. Use as setas e Enter para escolher.
  - apps fixados, arquivos recentes e "Todos os apps" em ordem alfabética
  - botões de conta, Explorador, Configurações e energia (bloquear, suspender, sair, reiniciar, desligar)
  - as combinações com a tecla Windows (Win+E, Win+D, Win+Shift+S...) continuam iguais
- **Relógio e bandeja**:
  - o relógio usa a fonte do tema; clicar nele abre notificações e calendário (Win+N)
  - os ícones de rede, volume e bateria abrem as configurações rápidas (Win+A)
- **Troca de tema na hora**: botão direito no botão Iniciar ou no fundo da dock → *Tema*

## Como usar

1. Dê dois cliques em **`compilar.bat`**. Ele gera o `HeroDock.exe` usando o compilador que já
   vem no Windows. O `HeroDock.exe` já está compilado nesta pasta; rode de novo só se mudar o código.
2. Dê dois cliques em **`HeroDock.exe`**.
   - A barra do Windows some e a dock aparece.
   - Na primeira vez ela fixa sozinha os apps mais comuns que existirem no seu PC (Explorador,
     Edge, Chrome, VS Code, Terminal...). Depois é só fixar e desafixar pelo botão direito.
3. Para iniciar junto com o Windows: botão direito no botão Iniciar da dock → *Iniciar com o Windows*.

### Opções (botão direito no botão Iniciar ou no fundo da dock)

| Opção | Padrão | O que faz |
| --- | --- | --- |
| Tema | Batman | Homem-Aranha, Batman ou Flash |
| Esconder a barra de tarefas do Windows | ligado | desligado, a dock fica logo acima da barra do Windows |
| Reservar espaço para a dock | ligado | janelas maximizadas param acima da dock em vez de ficar por baixo |
| Tecla Windows abre o menu do HeroDock | ligado | desligado, a tecla Windows volta a abrir o Iniciar do Windows |
| Iniciar com o Windows | desligado | abre o HeroDock ao entrar no Windows |

As configurações ficam em `%APPDATA%\HeroDock\config.txt`. Se algo der errado, há um log em
`%APPDATA%\HeroDock\erros.log`.

## Sair e voltar à barra do Windows

- Pelo menu: botão direito no botão Iniciar da dock → **Sair do HeroDock**. A barra do Windows volta
  como estava, inclusive a opção "ocultar automaticamente".
- Se o HeroDock travar ou for fechado à força e a barra não voltar, rode **`restaurar-barra.bat`**.
- Sem nada à mão: **Ctrl+Shift+Esc** abre o Gerenciador de Tarefas. Lá, finalize o HeroDock e
  reinicie o "Windows Explorer"; a barra volta (talvez em "ocultar automaticamente").

## Limitações conhecidas

- **Ícones da bandeja** (ex.: antivírus, Docker, OneDrive): a dock ainda não mostra os ícones dos
  outros programas que ficam ao lado do relógio. Para usá-los, desligue
  *Esconder a barra de tarefas do Windows* por um momento.
- **Vidro fumê**: é um fundo semitransparente com a textura, sem o desfoque (blur) do que está atrás.
- **Win+A e Win+N** com a barra do Windows escondida: não foi possível testar se as configurações
  rápidas e as notificações continuam abrindo em todas as versões do Windows 11.
- **Monitores com escalas diferentes** (ex.: 100% e 150%): a dock usa a escala do monitor principal,
  então pode ficar um pouco maior ou menor no outro.
- **Busca de arquivos**: usa o índice de pesquisa do Windows, então só acha o que está nas pastas
  indexadas (Documentos, Área de Trabalho...).
- Para reordenar os apps da dock, use *Mover para a esquerda/direita* no botão direito.
  Não dá para arrastar.

## Comandos úteis

```
HeroDock.exe --sair                       fecha o HeroDock aberto (devolve a barra)
HeroDock.exe --restaurar-barra            devolve a barra do Windows
HeroDock.exe --previa batman saida.png    desenha a dock + menu numa imagem
HeroDock.exe --previa flash saida.png co  idem, com "co" digitado na pesquisa
HeroDock.exe --diagnostico relatorio.txt  lista apps, janelas e como a dock as agrupa (não muda nada)
HeroDock.exe --teste relatorio.txt        roda por 6 s sem esconder a barra nem gravar nada e anota o resultado
```

## Personalizar os temas

Cada tema é a pasta `temas\<tema>\`:

- `tema.xaml`: cores, fontes e a frase da pesquisa
- `textura.png`: o fundo da dock
- `menu.png`: a arte do menu Iniciar
- `iniciar.png` e `iniciar-hover.png`: o botão Iniciar

Essas pastas são geradas pelo `node gerar.js`, na pasta de cima, a partir de `gerador/temas.js`:
mude as cores lá e gere de novo. Também dá para editar o `tema.xaml` direto.

Para criar um herói novo, copie uma pasta, troque as imagens e as cores e escolha o tema
pelo menu.

## Estrutura

```
HeroDock.exe            o programa (gerado pelo compilar.bat)
compilar.bat            compila src\*.cs com o csc do .NET Framework 4.x
restaurar-barra.bat     emergência: fecha o HeroDock e devolve a barra do Windows
temas\<tema>\           tema.xaml + imagens
previas\                imagens deste README (geradas com --previa)
src\
  Programa.cs           entrada e modos --previa / --diagnostico / --teste
  Controlador.cs        liga tudo: docks, menu, prévia, tecla Windows, tela cheia, menus de contexto
  Dock.cs               a dock (zoom, indicadores, relógio, bandeja)
  Previa.cs             miniaturas ao vivo das janelas (DWM)
  MenuIniciar.cs        menu Iniciar, pesquisa, fixados, recentes, todos os apps, energia
  Janelas.cs            janelas abertas e como viram ícones da dock
  Catalogo.cs           apps instalados, recentes e busca de arquivos
  Icones.cs             ícones dos apps (inclusive o logo sem placa dos apps da Store)
  BarraWindows.cs       esconde e devolve a barra do Windows, reserva espaço para a dock
  Teclado.cs            tecla Windows abrindo o menu do HeroDock
  Tema.cs, Ui.cs        carregamento dos temas e peças de interface
  Config.cs, Nativo.cs  configuração, log e chamadas ao Windows
```
