@echo off
chcp 65001 >nul
setlocal
REM ===================================================================
REM  1 - COMPILAR (so verifica se compila; nao gera pacote de publicacao)
REM  Proximo passo: gera_deploy.bat (gera o pacote)
REM ===================================================================
cd /d "%~dp0"

echo.
echo Compilando API-HorarioProfessor...
dotnet build "API-HorarioProfessor.csproj" -c Release
if errorlevel 1 goto erro

echo.
echo ===================================================================
echo  OK! Compilou sem erro.
echo  Proximo passo: gera_deploy.bat  (depois 3-publicar.bat)
echo ===================================================================
if not "%1"=="/auto" pause
exit /b 0

:erro
echo.
echo *** ERRO DE COMPILACAO - veja a mensagem acima. ***
if not "%1"=="/auto" pause
exit /b 1
