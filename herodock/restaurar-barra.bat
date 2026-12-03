@echo off
rem Fecha o HeroDock e devolve a barra de tarefas do Windows como estava antes.
rem Use se a barra sumiu e o HeroDock nao esta aparecendo (ex.: depois de um travamento).
setlocal
cd /d "%~dp0"

if exist HeroDock.exe (
  HeroDock.exe --sair
  timeout /t 2 /nobreak >nul
)
taskkill /im HeroDock.exe /f >nul 2>&1

if exist HeroDock.exe (
  HeroDock.exe --restaurar-barra
  echo Barra de tarefas do Windows restaurada.
) else (
  echo HeroDock.exe nao encontrado. Reiniciando o Explorer para a barra voltar...
  taskkill /im explorer.exe /f >nul 2>&1
  start explorer.exe
)
echo.
echo Se a barra ainda nao apareceu, encoste o mouse no pe da tela: ela pode ter ficado
echo em "ocultar automaticamente" (Configuracoes ^> Personalizacao ^> Barra de tarefas).
pause
