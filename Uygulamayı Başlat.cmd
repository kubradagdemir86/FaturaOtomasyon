@echo off
rem ================================================================
rem  Fatura ve Belge Isleme Otomasyonu - Uygulama baslatici
rem  Cift tiklayin: kodu derler (degisiklik yoksa birkac saniye surer)
rem  ve uygulamayi acar. Visual Studio acik olmasina gerek yoktur.
rem ================================================================
chcp 65001 >nul
cd /d "%~dp0"
title Fatura Otomasyonu baslatiliyor...

echo Uygulama hazirlaniyor, lutfen bekleyin...
dotnet build "src\FaturaOtomasyon.UI\FaturaOtomasyon.UI.csproj" -c Release --nologo -v q
if errorlevel 1 (
    echo.
    echo Derleme basarisiz oldu. Yukaridaki hata mesajlarini kontrol edin.
    pause
    exit /b 1
)

start "" "src\FaturaOtomasyon.UI\bin\Release\net10.0-windows\FaturaOtomasyon.UI.exe"
exit /b 0
