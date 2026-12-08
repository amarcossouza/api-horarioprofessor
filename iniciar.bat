chcp 65001 >nul
@echo on
REM ===================================================================
REM  INICIA A API HORARIO PROFESSOR (local)
REM  Importante: o tunel do banco (abrir-tunel-banco.bat) precisa estar
REM  aberto ANTES, numa janela separada. Esse bat nao abre mais o tunel
REM  sozinho - abra uma vez e deixe rodando.
REM ===================================================================
cd /d "%~dp0"

for /f "tokens=5" %%a in ('netstat -ano ^| findstr ":5000 " ^| findstr "LISTENING"') do (
    taskkill /PID %%a /F
)

dotnet run --verbosity normal
