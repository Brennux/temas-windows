# Temas de heróis para o Windows 11 (Windhawk)

Três temas completos — **Homem-Aranha**, **Batman** e **Flash** — no mesmo estilo dos
temas do [Windhawk](https://windhawk.net/): mudam a barra de tarefas, o botão
Iniciar, o menu Iniciar, a pesquisa, a central de notificações e vários popups do
Windows, além do papel de parede, da cor de destaque e da tela de bloqueio.

| Homem-Aranha | Batman | Flash |
| --- | --- | --- |
| ![Homem-Aranha](temas/homem-aranha/previa.png) | ![Batman](temas/batman/previa.png) | ![Flash](temas/flash/previa.png) |

> As prévias são simulações feitas com as cores e imagens de cada tema. O resultado
> real segue o layout do seu Windows.

> **Quer sem o Windhawk?** A pasta [`herodock/`](herodock/README.md) tem o **HeroDock**: uma dock
> com zoom e um menu Iniciar próprios, com os mesmos temas, que substituem a barra de
> tarefas sem precisar de mod nenhum.

## O que cada tema muda

| Área | Como |
| --- | --- |
| Barra de tarefas (fundo com textura, linha superior em degradê) | mod **Windows 11 Taskbar Styler** |
| Botão Iniciar com o emblema do herói (normal, ao passar o mouse, clicado) | Taskbar Styler |
| Botões dos apps: destaque do app ativo, indicador colorido, alerta | Taskbar Styler |
| Relógio e data com fonte do tema, bandeja do sistema | Taskbar Styler |
| Miniaturas das janelas, menus de contexto, dicas (tooltips) | Taskbar Styler |
| Alt+Tab, Visão de Tarefas (Win+Tab), popup de volume/brilho, popup de idioma, Snap Layouts | Taskbar Styler |
| Menu Iniciar (arte de fundo, borda, caixa de pesquisa com frase do herói, títulos e ícones) | mod **Windows 11 Start Menu Styler** |
| Menu de pesquisa (Win+S) | Start Menu Styler |
| Central de notificações, avisos (toasts), calendário, configurações rápidas, controles de mídia | mod **Windows 11 Notification Center Styler** |
| Jump lists (clique direito nos apps da barra) | Notification Center Styler |
| Papel de parede 4K, cor de destaque, modo escuro (e cursores pretos no Batman) | arquivo `.theme` do Windows |
| Tela de bloqueio | instalador |

## ⚠️ Antes de instalar: versão do Windows

Este PC está no **Windows 11 21H2** (build 22000). Segundo o próprio guia do
Windhawk, os mods "Styler" **costumam não funcionar no 21H2**. Papel de parede,
cores, cursores e tela de bloqueio funcionam em qualquer versão, mas para a barra
de tarefas, o Iniciar e as notificações temáticos, atualize o Windows pelo Windows
Update (23H2 ou 24H2). O 21H2 também já não recebe atualizações de segurança.

## Instalação

1. Instale o [Windhawk](https://windhawk.net/) (já está instalado neste PC).
2. Dê dois cliques em **`instalar.bat`** e escolha o tema. O instalador:
   - guarda o seu tema, papel de parede e tela de bloqueio atuais em `backup/`;
   - permite que o menu Iniciar leia as imagens do tema (ele roda isolado e, sem
     isso, o fundo do Iniciar não aparece);
   - aplica o `.theme` (papel de parede, cor de destaque, modo escuro);
   - troca a tela de bloqueio;
   - abre o Windhawk e copia, **uma de cada vez**, a configuração de cada mod.
3. Para cada um dos 3 mods, no Windhawk:
   1. vá em **Explore**, procure o mod e clique em **Install**;
   2. abra a aba **Settings** e ative o **Textual mode** (modo textual);
   3. apague o texto que estiver lá, cole (**Ctrl+V**) e clique em **Save settings**;
   4. volte ao instalador e pressione Enter para copiar a configuração do próximo mod.

| Arquivo | Mod |
| --- | --- |
| `temas/<tema>/windhawk/1-barra-de-tarefas.yaml` | Windows 11 Taskbar Styler |
| `temas/<tema>/windhawk/2-menu-iniciar.yaml` | Windows 11 Start Menu Styler |
| `temas/<tema>/windhawk/3-central-de-notificacoes.yaml` | Windows 11 Notification Center Styler |

Para trocar de tema depois, rode `instalar.bat` de novo e escolha outro: os 3 textos
substituem os anteriores.

### Instalação manual (sem o script)

- Dê dois cliques em `temas/<tema>/<Nome>.theme`.
- Abra cada `.yaml` da pasta `windhawk/`, copie tudo e cole no Textual mode do mod.
- Se o fundo do menu Iniciar ficar sem a arte, rode no PowerShell:
  `icacls "<pasta do tema>\assets" /grant "*S-1-15-2-1:(OI)(CI)(RX)" /T`

## Voltar ao visual anterior

- Dê dois cliques em **`restaurar.bat`**: reaplica o tema, o papel de parede e a tela
  de bloqueio que você tinha antes.
- No Windhawk, desative (**Disable**) ou desinstale os 3 mods Styler.

## Personalizar

**Cores sem gerar nada de novo:** no topo de cada texto colado no Windhawk ficam as
*style constants* (`corPrincipal`, `corDestaque`, `corPainel1`, `raio`…). Mude uma
delas na aba Settings do mod e todo o tema acompanha. As cores usam o formato
`#AARRGGBB` (`AA` é a opacidade: `FF` opaco, `80` meio transparente).

**Cores, frases e imagens:** edite `gerador/temas.js` (paletas, fontes do relógio,
frase da caixa de pesquisa) ou `gerador/arte.js` (desenhos) e rode:

```
node gerar.js              # gera os 3 temas (uns 25 segundos)
node gerar.js batman       # gera só um tema
node gerar.js --sem-imagens  # só refaz os textos do Windhawk e o .theme
```

As imagens são desenhadas por código (SVG) e convertidas em PNG pelo Microsoft Edge,
que já vem no Windows. As fontes vetoriais ficam em `temas/<tema>/assets/svg/`.

**Mudou a pasta do projeto de lugar?** Rode `instalar.bat` de novo: ele corrige o
caminho das imagens automaticamente.

## Mods extras que combinam (opcionais)

- **Taskbar height and icon size**: barra mais alta e ícones maiores.
- **Taskbar Clock Customization**: relógio com segundos, dia da semana, textos.
- **Start button always on the left**: Iniciar à esquerda com os ícones centralizados.

## Se algo não funcionar

- **A barra não mudou:** reinicie o Windows Explorer (Gerenciador de Tarefas →
  Windows Explorer → Reiniciar). Confira a versão do Windows (seção acima).
- **O menu Iniciar está sem a arte de fundo:** rode o instalador de novo (ele dá a
  permissão de leitura às imagens) e reabra o Iniciar.
- **Alguma parte ficou com a cor padrão:** os nomes internos dos elementos mudam
  entre versões do Windows. O resto do tema continua funcionando; a ferramenta
  [UWPSpy](https://ramensoftware.com/uwpspy) mostra os nomes no seu Windows.
- **Conflito com outros programas:** ExplorerPatcher, StartAllBack, Start11 e
  TranslucentTB mexem nas mesmas áreas e podem atrapalhar os mods.

Os alvos e estilos seguem os guias oficiais de estilo do Windhawk
([barra](https://github.com/ramensoftware/windows-11-taskbar-styling-guide),
[Iniciar](https://github.com/ramensoftware/windows-11-start-menu-styling-guide),
[notificações](https://github.com/ramensoftware/windows-11-notification-center-styling-guide)).

## Estrutura

```
instalar.bat / restaurar.bat   atalhos para o instalador
instalar.ps1                   instalador (PowerShell)
gerar.js                       gera tudo em temas/
gerador/                       paletas, desenhos, textos do Windhawk, .theme, prévia
temas/<tema>/
  <Nome>.theme                 tema do Windows
  windhawk/*.yaml              configurações dos 3 mods
  assets/                      imagens (papel de parede, botão Iniciar, barra, menu)
  previa.png                   prévia ilustrativa
backup/                        criado na instalação, guarda o seu visual original
herodock/                      dock + menu Iniciar próprios (sem Windhawk), ver herodock/README.md
```

Arte original feita para uso pessoal (fan art). Homem-Aranha é marca da Marvel;
Batman e Flash são marcas da DC Comics. Este projeto não tem ligação com elas.
