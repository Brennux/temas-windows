'use strict';

// Arquivo .theme do Windows: papel de parede, cor de destaque, modo escuro
// e (no Batman) cursores pretos. Dê dois cliques nele para aplicar.

function arquivoTheme(t, caminhoPapel) {
  const cursores = t.cursorPreto
    ? [
        '[Control Panel\\Cursors]',
        'Arrow=%SystemRoot%\\cursors\\arrow_r.cur',
        'Help=%SystemRoot%\\cursors\\help_r.cur',
        'AppStarting=%SystemRoot%\\cursors\\wait_r.cur',
        'Wait=%SystemRoot%\\cursors\\busy_r.cur',
        'Crosshair=%SystemRoot%\\cursors\\cross_r.cur',
        'IBeam=%SystemRoot%\\cursors\\beam_r.cur',
        'NWPen=%SystemRoot%\\cursors\\pen_r.cur',
        'No=%SystemRoot%\\cursors\\no_r.cur',
        'SizeNS=%SystemRoot%\\cursors\\size4_r.cur',
        'SizeWE=%SystemRoot%\\cursors\\size3_r.cur',
        'SizeNWSE=%SystemRoot%\\cursors\\size2_r.cur',
        'SizeNESW=%SystemRoot%\\cursors\\size1_r.cur',
        'SizeAll=%SystemRoot%\\cursors\\move_r.cur',
        'UpArrow=%SystemRoot%\\cursors\\up_r.cur',
        'Hand=',
        'Pin=%SystemRoot%\\cursors\\pin_r.cur',
        'Person=%SystemRoot%\\cursors\\person_r.cur',
        'DefaultValue=Windows Black',
        '',
      ]
    : [
        '[Control Panel\\Cursors]',
        'AppStarting=%SystemRoot%\\cursors\\aero_working.ani',
        'Arrow=%SystemRoot%\\cursors\\aero_arrow.cur',
        'Crosshair=',
        'Hand=%SystemRoot%\\cursors\\aero_link.cur',
        'Help=%SystemRoot%\\cursors\\aero_helpsel.cur',
        'IBeam=',
        'No=%SystemRoot%\\cursors\\aero_unavail.cur',
        'NWPen=%SystemRoot%\\cursors\\aero_pen.cur',
        'SizeAll=%SystemRoot%\\cursors\\aero_move.cur',
        'SizeNESW=%SystemRoot%\\cursors\\aero_nesw.cur',
        'SizeNS=%SystemRoot%\\cursors\\aero_ns.cur',
        'SizeNWSE=%SystemRoot%\\cursors\\aero_nwse.cur',
        'SizeWE=%SystemRoot%\\cursors\\aero_ew.cur',
        'UpArrow=%SystemRoot%\\cursors\\aero_up.cur',
        'Wait=%SystemRoot%\\cursors\\aero_busy.ani',
        'DefaultValue=Windows Default',
        '',
      ];

  return [
    `; Tema ${t.nome} - gerado por gerar.js`,
    '; Duplo clique para aplicar papel de parede, cor de destaque e modo escuro.',
    '',
    '[Theme]',
    `DisplayName=${t.nome} (Windhawk)`,
    'SetLogonBackground=0',
    '',
    ...cursores,
    '[Control Panel\\Desktop]',
    `Wallpaper=${caminhoPapel}`,
    'TileWallpaper=0',
    'WallpaperStyle=10',
    'Pattern=',
    '',
    '[VisualStyles]',
    'Path=%ResourceDir%\\Themes\\Aero\\Aero.msstyles',
    'ColorStyle=NormalColor',
    'Size=NormalSize',
    'AutoColorization=0',
    `ColorizationColor=0XC4${t.corWindows.toUpperCase()}`,
    'SystemMode=Dark',
    'AppMode=Dark',
    '',
    '[boot]',
    'SCRNSAVE.EXE=',
    '',
    '[MasterThemeSelector]',
    'MTSM=RJSPBS',
    '',
    '[Sounds]',
    'SchemeName=@%SystemRoot%\\System32\\mmres.dll,-800',
    '',
  ].join('\r\n');
}

module.exports = { arquivoTheme };
