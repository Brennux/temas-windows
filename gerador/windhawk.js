'use strict';

// Gera as configurações (YAML) dos três mods "Styler" do Windhawk:
//   - Windows 11 Taskbar Styler
//   - Windows 11 Start Menu Styler
//   - Windows 11 Notification Center Styler
// O YAML é colado em: mod > aba Settings > "Textual mode" (modo textual).
// Alvos e estilos seguem os guias oficiais de estilo do Windhawk
// (github.com/ramensoftware/windows-11-*-styling-guide).

// Coloca aspas simples só quando o YAML exigir.
function q(s) {
  const precisa = s === '' || /^[\s\-?:,[\]{}#&*!|>'"%@`]/.test(s) || /:\s|\s#|\s$/.test(s);
  return precisa ? `'${s.replace(/'/g, "''")}'` : s;
}

function montarYaml(titulo, constantes, secoes) {
  let out = `# ${titulo}\n# Cole TODO este texto em: Windhawk > mod > Settings > Textual mode, e clique em Save.\n`;
  out += "theme: ''\n";
  out += 'styleConstants:\n';
  for (const c of constantes) out += `  - ${q(c)}\n`;
  out += 'controlStyles:\n';
  for (const [comentario, regras] of secoes) {
    out += `  # --- ${comentario}\n`;
    for (const [alvo, estilos] of regras) {
      out += `  - target: ${q(alvo)}\n    styles:\n`;
      for (const s of estilos) out += `      - ${q(s)}\n`;
    }
  }
  return out;
}

const grad = (a, b, vertical = false) =>
  `<LinearGradientBrush StartPoint="0,0" EndPoint="${vertical ? '0,1' : '1,1'}"><GradientStop Color="${a}" Offset="0"/><GradientStop Color="${b}" Offset="1"/></LinearGradientBrush>`;
const solido = (c) => `<SolidColorBrush Color="${c}"/>`;
const imagem = (arquivo, stretch = 'Uniform', extra = '') => `<ImageBrush Stretch="${stretch}" ${extra}ImageSource="$pasta\\${arquivo}"/>`.replace('  ', ' ');

// Constantes comuns: cores + pincéis. Mudar uma cor aqui (ou nas
// "Style constants" do mod) muda o tema inteiro.
function constantesBase(t, extra = []) {
  const c = t.cores;
  return [
    ...extra,
    `corPrincipal=${c.principal}`,
    `corEscura=${c.escura}`,
    `corSecundaria=${c.secundaria}`,
    `corSecundariaEscura=${c.secundariaEscura}`,
    `corDestaque=${c.destaque}`,
    `corIndicador=${c.indicador}`,
    `corIndicadorAtivo=${c.indicadorAtivo}`,
    `corTexto=${c.texto}`,
    `corTextoSuave=${c.textoSuave}`,
    `corPainel1=${c.painel1}`,
    `corPainel2=${c.painel2}`,
    `corBorda1=${c.borda1}`,
    `corBorda2=${c.borda2}`,
    `corHover=${c.hover}`,
    `corAtivo1=${c.ativo1}`,
    `corAtivo2=${c.ativo2}`,
    `corAlerta=${c.alerta}`,
    `corCartao=${c.cartao}`,
    `corCaixa=${c.caixa}`,
    'raio=8',
    `painel=${grad('$corPainel1', '$corPainel2')}`,
    `borda=${grad('$corBorda1', '$corBorda2')}`,
    `ativo=${grad('$corAtivo1', '$corAtivo2', true)}`,
  ];
}

// Menus de contexto e dicas (tooltips) — iguais nos três mods.
function menusEDicas() {
  return [
    'Menus de contexto e dicas',
    [
      ['MenuFlyoutPresenter', ['CornerRadius=$raio']],
      ['MenuFlyoutPresenter > Border', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1', 'CornerRadius=$raio']],
      ['ToolTip > ContentPresenter#LayoutRoot', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1', 'CornerRadius=6']],
    ],
  ];
}

/* ------------------------------------------------------------------ */
/* Barra de tarefas                                                     */
/* ------------------------------------------------------------------ */

function barraDeTarefas(t, pastaAssets) {
  const f = t.fontes;
  const INICIAR = 'Taskbar.ExperienceToggleButton#LaunchListButton[AutomationProperties.AutomationId=StartButton]';
  const estadosIniciar = [
    ['InactiveNormal', 'iniciar.png'],
    ['InactivePointerOver', 'iniciar-hover.png'],
    ['InactivePressed', 'iniciar-pressionado.png'],
    ['ActiveNormal', 'iniciar-hover.png'],
    ['ActivePointerOver', 'iniciar-hover.png'],
    ['ActivePressed', 'iniciar-pressionado.png'],
  ].map(([estado, arq]) => `Background@${estado}:=${imagem(arq)}`);

  const relogio = ['Foreground=$corTexto', `FontFamily=${f.relogio}`, `FontWeight=${f.pesoRelogio}`];
  if (f.estiloRelogio !== 'Normal') relogio.push(`FontStyle=${f.estiloRelogio}`);
  const data = ['Foreground=$corTextoSuave', `FontFamily=${f.relogio}`, `FontWeight=${f.pesoData}`];
  if (f.estiloRelogio !== 'Normal') data.push(`FontStyle=${f.estiloRelogio}`);

  const secoes = [
    [
      'Fundo da barra (imagem por cima de um degradê de reserva)',
      [
        ['Taskbar.TaskbarFrame > Grid#RootGrid > Taskbar.TaskbarBackground > Grid', [`Background:=${grad('$corEscura', '$corPrincipal')}`]],
        [
          'Taskbar.TaskbarFrame > Grid#RootGrid > Taskbar.TaskbarBackground > Grid > Rectangle#BackgroundFill',
          [`Fill:=${imagem('barra-de-tarefas.png', 'UniformToFill', 'AlignmentX="Left" ')}`],
        ],
        ['Rectangle#BackgroundStroke', ['Fill:=$borda']],
      ],
    ],
    [
      'Botão Iniciar com o emblema do herói',
      [
        [
          `${INICIAR} > Taskbar.TaskListButtonPanel@CommonStates > Grid > Border#BackgroundElement, ${INICIAR} > Taskbar.TaskListButtonPanel@CommonStates > Border#BackgroundElement`,
          estadosIniciar,
        ],
        [
          `${INICIAR} > Taskbar.TaskListButtonPanel > Grid > Microsoft.UI.Xaml.Controls.AnimatedVisualPlayer#Icon, ${INICIAR} > Taskbar.TaskListButtonPanel > Microsoft.UI.Xaml.Controls.AnimatedVisualPlayer#Icon`,
          ['Visibility=Collapsed'],
        ],
      ],
    ],
    [
      'Botões dos apps abertos',
      [
        [
          'Grid#IconPanel@CommonStates > Border#BackgroundElement, Taskbar.TaskListLabeledButtonPanel@CommonStates > Border#BackgroundElement',
          [
            'CornerRadius=$raio',
            `Background@InactivePointerOver:=${solido('$corHover')}`,
            `Background@InactivePressed:=${solido('$corHover')}`,
            'Background@ActiveNormal:=$ativo',
            'Background@ActivePointerOver:=$ativo',
            'Background@ActivePressed:=$ativo',
            `Background@MultiWindowPointerOver:=${solido('$corHover')}`,
            'Background@MultiWindowActive:=$ativo',
            `Background@RequestingAttention:=${grad('$corAlerta', '$corEscura', true)}`,
          ],
        ],
        ['Border#MultiWindowElement', ['CornerRadius=$raio', `Background:=${solido('$corHover')}`]],
        [
          'Grid#IconPanel@RunningIndicatorStates > Rectangle#RunningIndicator, Taskbar.TaskListLabeledButtonPanel@RunningIndicatorStates > Rectangle#RunningIndicator',
          [
            'Fill=$corIndicador',
            'Height=3',
            'RadiusX=1.5',
            'RadiusY=1.5',
            'Fill@ActiveRunningIndicator=$corIndicadorAtivo',
            'Width@ActiveRunningIndicator=20',
            'Fill@RequestingAttentionRunningIndicator=$corAlerta',
          ],
        ],
        ['TextBlock#LabelControl', ['Foreground=$corTexto']],
        ['Rectangle#DeterminateProgressBarIndicator', ['Fill=$corIndicadorAtivo']],
        ['Rectangle#IndeterminateProgressBarIndicator, Rectangle#IndeterminateProgressBarIndicator2', ['Fill=$corIndicadorAtivo']],
      ],
    ],
    [
      'Miniaturas das janelas (ao passar o mouse nos apps)',
      [
        ['Taskbar.TaskbarBackground#HoverFlyoutBackgroundControl > Grid > Rectangle#BackgroundFill', ['Fill=Transparent']],
        ['Border#HoverFlyoutBackground', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=$raio']],
        ['Taskbar.TaskItemThumbnailView > Grid@CommonStates > Border#BackgroundBorder', [`Background@PointerOver:=${solido('$corHover')}`, 'CornerRadius=$raio']],
        ['TextBlock#DisplayNameTextBlock', ['Foreground=$corTexto']],
      ],
    ],
    [
      'Bandeja do sistema e relógio',
      [
        ['TextBlock#TimeInnerTextBlock', relogio],
        ['TextBlock#DateInnerTextBlock', data],
        [
          'SystemTray.OmniButton > Grid@CommonStates > Border#BackgroundBorder',
          [
            'CornerRadius=$raio',
            `Background@PointerOver:=${solido('$corHover')}`,
            `Background@Pressed:=${solido('$corHover')}`,
            'Background@Checked:=$ativo',
            'Background@CheckedPointerOver:=$ativo',
            'Background@CheckedPressed:=$ativo',
          ],
        ],
        [
          'SystemTray.NotifyIconView > Grid#ContainerGrid@ > Border#BackgroundBorder, SystemTray.IconView > Grid#ContainerGrid@ > Border#BackgroundBorder, SystemTray.ChevronIconView > Grid#ContainerGrid@ > Border#BackgroundBorder',
          ['CornerRadius=$raio', `Background@PointerOver:=${solido('$corHover')}`, `Background@Pressed:=${solido('$corHover')}`, 'Background@CheckedNormal:=$ativo'],
        ],
        ['Border#OverflowFlyoutBackgroundBorder', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=$raio']],
        ['Grid#ContainerGrid@ > Rectangle#ShowDesktopPipe', ['Fill@PointerOver=$corDestaque', 'Width=3']],
      ],
    ],
    [
      'Alt+Tab e Visão de Tarefas (Win+Tab)',
      [
        ['WindowsInternal.ComposableShell.Experiences.Switcher.AltTab > Grid#ModalRootGrid > Border#BackgroundElement', ['Background=Transparent']],
        [
          'WindowsInternal.ComposableShell.Experiences.Switcher.AltTab > Grid#ModalRootGrid > Border#BackgroundElement > WindowsInternal.ComposableShell.Experiences.Switcher.SwitchItemList',
          ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=2'],
        ],
        ['TextBlock#DisplayName', ['Foreground=$corTexto']],
        [
          'Windows.UI.Xaml.Controls.Border#BackgroundDimmingLayer',
          [`Background:=<LinearGradientBrush StartPoint="0,0" EndPoint="1,1" Opacity="0.85"><GradientStop Color="$corSecundariaEscura" Offset="0"/><GradientStop Color="$corEscura" Offset="1"/></LinearGradientBrush>`],
        ],
      ],
    ],
    [
      'Popups de volume/brilho, idioma e Snap Layouts',
      [
        ['Grid#ConfirmatorMainGrid', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=$raio']],
        ['Windows.UI.Xaml.Shapes.Rectangle#HorizontalDecreaseRect', ['Fill=$corIndicadorAtivo']],
        ['TextBlock#volumeLevelText', ['Foreground=$corTexto', `FontFamily=${f.relogio}`, `FontWeight=${f.pesoRelogio}`]],
        [
          'WindowsInternal.ComposableShell.Experiences.TextInput.Common.InputSwitcher > ContentControl > ContentPresenter > Grid',
          ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=$raio'],
        ],
        ['WindowsInternal.ComposableShell.Experiences.TextInput.Common.InputSwitcher > ContentControl > ContentPresenter > Grid > Grid', ['Background=Transparent', 'BorderBrush=Transparent']],
        ['Border#SnapPickerBorder', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=$raio']],
        ['Border#SnapBarBorder', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=$raio']],
      ],
    ],
    menusEDicas(),
  ];
  return montarYaml(`Tema ${t.nome} - Windows 11 Taskbar Styler`, constantesBase(t, [`pasta=${pastaAssets}`]), secoes);
}

/* ------------------------------------------------------------------ */
/* Menu Iniciar e Pesquisa                                              */
/* ------------------------------------------------------------------ */

function menuIniciar(t, pastaAssets) {
  const secoes = [
    [
      'Fundo do menu Iniciar (arte do tema por cima de um degradê de reserva)',
      [
        ['Border#AcrylicBorder', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=2', 'CornerRadius=12']],
        ['Border#AcrylicOverlay', [`Background:=${imagem('menu-iniciar.png', 'UniformToFill')}`, 'Opacity=1', 'CornerRadius=12']],
        ['Border#StartDropShadow, Border#RootGridDropShadow, Border#DropShadow', ['CornerRadius=12']],
      ],
    ],
    [
      'Caixa de pesquisa do Iniciar',
      [
        [
          'StartMenu.SearchBoxToggleButton > Grid > Border#BorderElement, StartDocked.SearchBoxToggleButton > Grid > Border#BorderElement',
          [`Background:=${solido('$corCaixa')}`, 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=18'],
        ],
        ['TextBlock#PlaceholderText', [`Text=${t.frasePesquisa}`, 'Foreground=$corTextoSuave']],
      ],
    ],
    [
      'Textos, títulos e ícones',
      [
        ['TextBlock#PinnedListHeaderText', ['Foreground=$corDestaque', 'FontWeight=Bold']],
        ['TextBlock#AllAppsHeading', ['Foreground=$corDestaque', 'FontWeight=Bold']],
        ['TextBlock#AppDisplayName', ['Foreground=$corTexto']],
        ['FontIcon > Grid > TextBlock', ['Foreground=$corDestaque']],
        ['Grid#DroppedFlickerWorkaroundWrapper > Border#BackgroundBorder', ['CornerRadius=$raio']],
      ],
    ],
    [
      'Barra inferior (usuário e botão de desligar)',
      [
        ['Grid#NavPanePlaceholder', [`Background:=${solido('$corCartao')}`, 'BorderBrush:=$borda', 'BorderThickness=0,1,0,0']],
        ['StartDocked.NavigationPaneView#NavigationPane', [`Background:=${solido('$corCartao')}`]],
      ],
    ],
    [
      'Menu de pesquisa (ícone de lupa / Win+S)',
      [
        ['Border#AppBorder, Border#AccentAppBorder', ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=2', 'CornerRadius=12']],
        ['Border#LayerBorder, Border#AccentLayerBorder', ['Visibility=Collapsed']],
        ['Grid#OuterBorderGrid', ['CornerRadius=12']],
        ['Border#dropshadow', ['CornerRadius=12']],
        ['Border#TaskbarSearchBackground', [`Background:=${solido('$corCaixa')}`, 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=18']],
        ['TextBlock#PlaceholderTextContentPresenter', ['Foreground=$corTextoSuave']],
      ],
    ],
    menusEDicas(),
  ];
  return montarYaml(`Tema ${t.nome} - Windows 11 Start Menu Styler`, constantesBase(t, [`pasta=${pastaAssets}`]), secoes);
}

/* ------------------------------------------------------------------ */
/* Central de notificações, calendário, configurações rápidas          */
/* ------------------------------------------------------------------ */

function centralDeNotificacoes(t) {
  const painel = ['Background:=$painel', 'BorderBrush:=$borda', 'BorderThickness=1.5', 'CornerRadius=12'];
  const secoes = [
    [
      'Painéis: notificações, calendário, configurações rápidas e mídia',
      [
        ['Grid#NotificationCenterGrid', painel],
        ['Grid#CalendarCenterGrid', painel],
        ['Grid#ControlCenterRegion', painel],
        ['Grid#MediaTransportControlsRegion', painel],
        [
          'Border#CalendarHeaderMinimizedOverlay, ScrollViewer#CalendarControlScrollViewer, Grid#FocusGrid, Grid#L1Grid > Border, Grid#MediaTransportControlsRoot',
          ['Background=Transparent'],
        ],
      ],
    ],
    [
      'Notificações e avisos (toasts)',
      [
        ['Border#ItemOpaquePlating', [`Background:=${solido('$corCartao')}`]],
        ['ActionCenter.FlexibleItemView, Border#ItemOpaquePlating', ['CornerRadius=$raio']],
        ['Border#ToastBackgroundBorder, Border#ToastBackgroundBorder2', painel],
        ['TextBlock#SenderName', ['Foreground=$corDestaque', 'FontWeight=SemiBold']],
      ],
    ],
    [
      'Configurações rápidas (Wi-Fi, volume, brilho)',
      [
        ['Grid#HorizontalTemplate > Rectangle#HorizontalDecreaseRect', ['Fill=$corIndicadorAtivo']],
        ['Grid#FooterGrid', [`Background:=${solido('$corCartao')}`]],
      ],
    ],
    [
      'Jump lists (clique direito nos apps da barra)',
      [
        ['Border#JumpListRestyledAcrylic', painel],
        [
          'JumpViewUI.JumpListListViewItem > Grid#LayoutRoot@CommonStates > Border#BackgroundBorder, JumpViewUI.SystemItemListViewItem > Grid#LayoutRoot@CommonStates > Border#BackgroundBorder',
          ['CornerRadius=6', `Background@PointerOver:=${solido('$corHover')}`, 'Background@Pressed:=$ativo'],
        ],
        ['TextBlock#HeadingTextBlock', ['Foreground=$corDestaque']],
      ],
    ],
    menusEDicas(),
  ];
  return montarYaml(`Tema ${t.nome} - Windows 11 Notification Center Styler`, constantesBase(t), secoes);
}

module.exports = { barraDeTarefas, menuIniciar, centralDeNotificacoes };
