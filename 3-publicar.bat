@echo off
chcp 65001 >nul
setlocal
REM ===================================================================
REM  3 - PUBLICAR (compacta o pacote num arquivo so, envia via SSH,
REM  descompacta no servidor, ajusta a permissao de execucao e reinicia
REM  o servico)
REM  Precisa ter rodado antes o gera_deploy.bat (gera o pacote).
REM  So ACRESCENTA/ATUALIZA arquivos no servidor - nunca apaga nada que
REM  ja esta la.
REM ===================================================================
cd /d "%~dp0"
set "PACOTE=bin\Release\net8.0\linux-x64\publish"
set "SERVIDOR=root@134.209.164.87"
set "TMP_REMOTO=/tmp/deploy-horarioprofessor-api"
set "DESTINO=/var/www/horarioprofessor-api"
set "SERVICO=horarioprofessor-api"
set "EXECUTAVEL=API-HorarioProfessor"
set "PACOTE_TGZ=%TEMP%\deploy-horarioprofessor-api.tar.gz"

if not exist "%PACOTE%\%EXECUTAVEL%" (
    echo.
    echo *** Pacote nao encontrado em %PACOTE% ***
    echo *** Rode antes o gera_deploy.bat ***
    pause
    exit /b 1
)

echo.
echo [1/3] Compactando e enviando o pacote (um arquivo so, mais rapido)...
if exist "%PACOTE_TGZ%" del /f /q "%PACOTE_TGZ%"
tar -czf "%PACOTE_TGZ%" -C "%PACOTE%" .
if errorlevel 1 goto erro
ssh %SERVIDOR% "rm -rf %TMP_REMOTO% && mkdir -p %TMP_REMOTO%"
if errorlevel 1 goto erro
scp "%PACOTE_TGZ%" %SERVIDOR%:%TMP_REMOTO%/pacote.tar.gz
if errorlevel 1 goto erro
del /f /q "%PACOTE_TGZ%"

echo.
echo [2/3] Descompactando em %DESTINO%, ajustando permissao e reiniciando %SERVICO%...
ssh %SERVIDOR% "mkdir -p %DESTINO% && tar -xzf %TMP_REMOTO%/pacote.tar.gz -C %DESTINO% && chmod +x %DESTINO%/%EXECUTAVEL% && rm -rf %TMP_REMOTO% && systemctl restart %SERVICO% && sleep 2 && systemctl status %SERVICO% --no-pager -l"
if errorlevel 1 goto erro

echo.
echo ===================================================================
echo  [3/3] PUBLICADO! Servico %SERVICO% reiniciado.
echo ===================================================================
if not "%1"=="/auto" pause
exit /b 0

:erro
echo.
echo *** ERRO ao publicar. Veja a mensagem acima. ***
if not "%1"=="/auto" pause
exit /b 1
