<#
  Instala um tema de herói no Windows 11 (Homem-Aranha, Batman ou Flash).

  O que este script faz:
    1. Guarda o tema, o papel de parede e a tela de bloqueio atuais (só na 1a vez).
    2. Libera a leitura das imagens pelo menu Iniciar e pela Central de Notificações
       (esses processos rodam isolados e não leem a pasta Documentos sem permissão).
    3. Aplica o arquivo .theme: papel de parede, cor de destaque, modo escuro.
    4. Troca a imagem da tela de bloqueio.
    5. Copia, uma de cada vez, as configurações dos 3 mods do Windhawk para a
       área de transferência, para você colar no "Textual mode" de cada mod.

  Uso:
    instalar.bat                      menu interativo
    instalar.bat -Tema batman         instala direto
    instalar.bat -Restaurar           volta ao tema que você tinha antes
#>
param(
    [ValidateSet('homem-aranha', 'batman', 'flash')]
    [string]$Tema,
    [switch]$Restaurar,
    [switch]$SemTelaDeBloqueio
)

$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$pastaBackup = Join-Path $raiz 'backup'

$mods = @(
    @{ Arquivo = '1-barra-de-tarefas.yaml'; Mod = 'Windows 11 Taskbar Styler'; Area = 'barra de tarefas, botão Iniciar, bandeja, relógio, Alt+Tab, popups' },
    @{ Arquivo = '2-menu-iniciar.yaml'; Mod = 'Windows 11 Start Menu Styler'; Area = 'menu Iniciar e menu de pesquisa' },
    @{ Arquivo = '3-central-de-notificacoes.yaml'; Mod = 'Windows 11 Notification Center Styler'; Area = 'notificações, calendário, configurações rápidas, jump lists' }
)

function Escrever-Passo([string]$texto) {
    Write-Host ''
    Write-Host "== $texto" -ForegroundColor Cyan
}

function Iniciar-WinRT {
    Add-Type -AssemblyName System.Runtime.WindowsRuntime
    $null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
    $null = [Windows.System.UserProfile.LockScreen, Windows.System.UserProfile, ContentType = WindowsRuntime]
}

function Aguardar-Operacao($operacao, [Type]$tipo) {
    $metodo = [System.WindowsRuntimeSystemExtensions].GetMethods() |
        Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } |
        Select-Object -First 1
    $tarefa = $metodo.MakeGenericMethod($tipo).Invoke($null, @($operacao))
    $null = $tarefa.Wait(-1)
    return $tarefa.Result
}

function Aguardar-Acao($acao) {
    $metodo = [System.WindowsRuntimeSystemExtensions].GetMethods() |
        Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction' } |
        Select-Object -First 1
    $tarefa = $metodo.Invoke($null, @($acao))
    $null = $tarefa.Wait(-1)
}

function Definir-TelaDeBloqueio([string]$imagem) {
    Iniciar-WinRT
    $arquivo = Aguardar-Operacao ([Windows.Storage.StorageFile]::GetFileFromPathAsync($imagem)) ([Windows.Storage.StorageFile])
    Aguardar-Acao ([Windows.System.UserProfile.LockScreen]::SetImageFileAsync($arquivo))
}

function Salvar-TelaDeBloqueioAtual([string]$destino) {
    Iniciar-WinRT
    $origem = [Windows.System.UserProfile.LockScreen]::GetImageStream()
    # Chamada direta não funciona no PowerShell 5.1 (não acha a sobrecarga); por reflexão funciona.
    $metodo = [System.IO.WindowsRuntimeStreamExtensions].GetMethod('AsStreamForRead', [Type[]]@([Windows.Storage.Streams.IInputStream]))
    $leitura = $metodo.Invoke($null, @($origem))
    $saida = [System.IO.File]::Create($destino)
    try { $leitura.CopyTo($saida) } finally { $saida.Close(); $leitura.Close() }
}

# Troca a linha "Wallpaper=" de um .theme e grava em UTF-16 (formato que o Windows usa).
function Gravar-Theme([string]$origem, [string]$destino, [string]$papel) {
    $texto = [System.IO.File]::ReadAllText($origem)
    $texto = [regex]::Replace($texto, '(?m)^Wallpaper=.*$', "Wallpaper=$papel")
    [System.IO.File]::WriteAllText($destino, $texto, [System.Text.Encoding]::Unicode)
}

function Fazer-Backup {
    if (Test-Path (Join-Path $pastaBackup 'tema-original.theme')) {
        Write-Host 'Backup do tema original já existe (não será sobrescrito).'
        return
    }
    New-Item -ItemType Directory -Force -Path $pastaBackup | Out-Null

    $temaAtual = (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes' -ErrorAction SilentlyContinue).CurrentTheme
    if (-not $temaAtual -or -not (Test-Path $temaAtual)) {
        $temaAtual = Join-Path $env:SystemRoot 'Resources\Themes\aero.theme'
    }

    # O papel de parede pode estar num arquivo que o Windows sobrescreve depois,
    # então guardamos uma cópia da imagem.
    $papelAtual = (Get-ItemProperty 'HKCU:\Control Panel\Desktop' -ErrorAction SilentlyContinue).WallPaper
    $copiaPapel = $null
    if ($papelAtual -and (Test-Path $papelAtual)) {
        $copiaPapel = Join-Path $pastaBackup ('papel-de-parede-original' + [System.IO.Path]::GetExtension($papelAtual))
        Copy-Item $papelAtual $copiaPapel -Force
    } else {
        $transcodificado = Join-Path $env:APPDATA 'Microsoft\Windows\Themes\TranscodedWallpaper'
        if (Test-Path $transcodificado) {
            $copiaPapel = Join-Path $pastaBackup 'papel-de-parede-original.jpg'
            Copy-Item $transcodificado $copiaPapel -Force
        }
    }

    if ($copiaPapel) {
        Gravar-Theme $temaAtual (Join-Path $pastaBackup 'tema-original.theme') $copiaPapel
    } else {
        Copy-Item $temaAtual (Join-Path $pastaBackup 'tema-original.theme') -Force
    }

    try {
        Salvar-TelaDeBloqueioAtual (Join-Path $pastaBackup 'tela-de-bloqueio-original.jpg')
    } catch {
        Write-Host "Não consegui guardar a tela de bloqueio atual: $($_.Exception.Message)" -ForegroundColor Yellow
    }
    Write-Host "Backup salvo em $pastaBackup"
}

function Restaurar-Original {
    $theme = Join-Path $pastaBackup 'tema-original.theme'
    if (-not (Test-Path $theme)) {
        Write-Host 'Nenhum backup encontrado. Aplicando o tema padrão do Windows.' -ForegroundColor Yellow
        $theme = Join-Path $env:SystemRoot 'Resources\Themes\aero.theme'
    }
    Escrever-Passo 'Restaurando o tema do Windows'
    Start-Process $theme

    $bloqueio = Join-Path $pastaBackup 'tela-de-bloqueio-original.jpg'
    if (Test-Path $bloqueio) {
        try { Definir-TelaDeBloqueio $bloqueio; Write-Host 'Tela de bloqueio restaurada.' }
        catch { Write-Host "Não consegui restaurar a tela de bloqueio: $($_.Exception.Message)" -ForegroundColor Yellow }
    }

    Escrever-Passo 'Windhawk'
    Write-Host 'Para tirar o visual da barra, do Iniciar e das notificações, abra o Windhawk'
    Write-Host 'e desative (Disable) ou desinstale os 3 mods "Windows 11 ... Styler".'
}

function Escolher-Tema {
    Write-Host ''
    Write-Host 'Qual tema você quer instalar?' -ForegroundColor Cyan
    Write-Host '  1) Homem-Aranha'
    Write-Host '  2) Batman'
    Write-Host '  3) Flash'
    Write-Host '  4) Restaurar o tema original'
    switch (Read-Host 'Digite o número') {
        '1' { return 'homem-aranha' }
        '2' { return 'batman' }
        '3' { return 'flash' }
        '4' { return 'restaurar' }
        default { throw 'Opção inválida.' }
    }
}

# ------------------------------------------------------------------ #

if ($Restaurar) { Restaurar-Original; return }
if (-not $Tema) {
    $Tema = Escolher-Tema
    if ($Tema -eq 'restaurar') { Restaurar-Original; return }
}

$pasta = Join-Path $raiz "temas\$Tema"
$assets = Join-Path $pasta 'assets'
$papel = Join-Path $assets 'papel-de-parede.png'
if (-not (Test-Path $papel)) {
    throw "Imagens não encontradas em $assets. Rode 'node gerar.js' na pasta do projeto primeiro."
}
$arquivoTheme = Get-ChildItem $pasta -Filter '*.theme' | Select-Object -First 1
$nome = [System.IO.Path]::GetFileNameWithoutExtension($arquivoTheme.Name)

$build = [System.Environment]::OSVersion.Version.Build
if ($build -lt 22621) {
    Write-Host ''
    Write-Host "AVISO: seu Windows 11 é a versão 21H2 (build $build). Os mods Styler do Windhawk" -ForegroundColor Yellow
    Write-Host 'costumam NÃO funcionar nela. Papel de parede, cores e tela de bloqueio funcionam;' -ForegroundColor Yellow
    Write-Host 'para a barra/Iniciar/notificações temáticos, atualize o Windows (Windows Update).' -ForegroundColor Yellow
}

Escrever-Passo "Instalando o tema $nome"

Escrever-Passo '1/5 Backup do tema atual'
Fazer-Backup

Escrever-Passo '2/5 Permissão de leitura das imagens'
# S-1-15-2-1 = "Todos os pacotes de aplicativos", S-1-15-2-2 = pacotes restritos.
& icacls $assets /grant '*S-1-15-2-1:(OI)(CI)(RX)' '*S-1-15-2-2:(OI)(CI)(RX)' /T /Q | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host 'icacls falhou; o fundo do menu Iniciar pode não aparecer.' -ForegroundColor Yellow }
else { Write-Host 'Ok.' }

Escrever-Passo '3/5 Papel de parede, cor de destaque e modo escuro'
# Regrava o caminho do papel de parede caso a pasta tenha sido movida.
Gravar-Theme $arquivoTheme.FullName $arquivoTheme.FullName $papel
Start-Process $arquivoTheme.FullName
Write-Host 'Tema aplicado (a janela de Configurações pode abrir; pode fechá-la).'

Escrever-Passo '4/5 Tela de bloqueio'
if ($SemTelaDeBloqueio) {
    Write-Host 'Pulado.'
} else {
    try { Definir-TelaDeBloqueio $papel; Write-Host 'Ok.' }
    catch { Write-Host "Não consegui trocar a tela de bloqueio: $($_.Exception.Message)" -ForegroundColor Yellow }
}

Escrever-Passo '5/5 Windhawk (barra de tarefas, Iniciar e notificações)'
$windhawk = Join-Path $env:ProgramFiles 'Windhawk\windhawk.exe'
if (Test-Path $windhawk) {
    Start-Process $windhawk
} else {
    Write-Host 'Windhawk não encontrado. Baixe em https://windhawk.net e rode este script de novo.' -ForegroundColor Yellow
    return
}
Write-Host 'Para cada mod abaixo: no Windhawk, procure o mod em "Explore", clique em Install,'
Write-Host 'depois abra a aba "Settings", ative o modo "Textual mode", apague o texto,'
Write-Host 'cole (Ctrl+V) e clique em "Save settings".'

foreach ($m in $mods) {
    $yaml = [System.IO.File]::ReadAllText((Join-Path $pasta "windhawk\$($m.Arquivo)"), [System.Text.Encoding]::UTF8)
    # Atualiza o caminho das imagens caso a pasta tenha sido movida.
    $yaml = [regex]::Replace($yaml, '(?m)^(\s*- )pasta=.*$', { param($x) $x.Groups[1].Value + "pasta=$assets" })
    Set-Clipboard -Value $yaml
    Write-Host ''
    Write-Host "Mod: $($m.Mod)" -ForegroundColor Green
    Write-Host "     ($($m.Area))"
    Write-Host '     Configuração copiada. Cole no Textual mode do mod e salve.'
    $null = Read-Host '     Pressione Enter para continuar'
}

Write-Host ''
Write-Host "Pronto! Tema $nome instalado." -ForegroundColor Cyan
Write-Host 'Se a barra não mudar, reinicie o Windows Explorer (Gerenciador de Tarefas > Windows Explorer > Reiniciar).'
Write-Host 'Para voltar ao visual anterior: restaurar.bat'
