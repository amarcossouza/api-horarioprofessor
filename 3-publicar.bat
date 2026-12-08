@echo off
chcp 65001 >nul
setlocal
REM ===================================================================
REM  3 - PUBLICAR (envia o pacote para o servidor via SSH e reinicia o servico)
REM  Precisa ter rodado antes o gera_deploy.bat (gera o pacote).
REM  So ACRESCENTA/ATUALIZA arquivos no servidor - nunca apaga nada que
REM  ja esta la (nao usa --delete).
REM ===================================================================
cd /d "%~dp0"
set "PACOTE=bin\Release\net8.0\linux-x64\publish"
set "SERVIDOR=root@134.209.164.87"
set "TMP_REMOTO=/tmp/deploy-horarioprofessor-api"
set "DESTINO=/var/www/horarioprofessor-api"
set "SERVICO=horarioprofessor-api"

if not exist "%PACOTE%\API-HorarioProfessor" (
    echo.
    echo *** Pacote nao encontrado em %PACOTE% ***
    echo *** Rode antes o gera_deploy.bat ***
    pause
    exit /b 1
)

echo.
echo [1/3] Enviando arquivos para o servidor (pasta temporaria)...
ssh %SERVIDOR% "rm -rf %TMP_REMOTO% && mkdir -p %TMP_REMOTO%"
if errorlevel 1 goto erro
scp -r "%PACOTE%" %SERVIDOR%:%TMP_REMOTO%/pacote
if errorlevel 1 goto erro

echo.
echo [2/3] Copiando para %DESTINO% e reiniciando o servico %SERVICO%...
ssh %SERVIDOR% "mkdir -p %DESTINO% && (command -v rsync >/dev/null 2>&1 && rsync -a %TMP_REMOTO%/pacote/ %DESTINO%/ || cp -rf %TMP_REMOTO%/pacote/. %DESTINO%/) ; rm -rf %TMP_REMOTO% && systemctl restart %SERVICO% && sleep 2 && systemctl status %SERVICO% --no-pager -l"
if errorlevel 1 goto erro

echo.
echo ===================================================================
echo  [3/3] PUBLICADO! Servico %SERVICO% reiniciado.
echo ===================================================================
pause
exit /b 0

:erro
echo.
echo *** ERRO ao publicar. Veja a mensagem acima. ***
pause
exit /b 1
