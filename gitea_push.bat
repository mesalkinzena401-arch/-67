@echo off
setlocal
chcp 866 >nul
cd /d "%~dp0"
title Пациент 67: отправка в Gitea
set "URL=https://gitea.ktk-45.ru/Mesha/--------67.git"

rem --- ищем git: обычный или встроенный в Visual Studio
set "GIT="
for /f "delims=" %%G in ('where git 2^>nul') do if not defined GIT set "GIT=%%G"
if not defined GIT if exist "%ProgramFiles%\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Git\cmd\git.exe"
if not defined GIT if exist "%LocalAppData%\Programs\Git\cmd\git.exe" set "GIT=%LocalAppData%\Programs\Git\cmd\git.exe"
if not defined GIT for %%V in (18 2022) do for %%E in (Community Professional Enterprise) do if exist "%ProgramFiles%\Microsoft Visual Studio\%%V\%%E\Common7\IDE\CommonExtensions\Microsoft\TeamFoundation\Team Explorer\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Microsoft Visual Studio\%%V\%%E\Common7\IDE\CommonExtensions\Microsoft\TeamFoundation\Team Explorer\Git\cmd\git.exe"
if not defined GIT echo Git не найден. Установите его с git-scm.com и запустите файл снова.& goto fail
echo Git: %GIT%

"%GIT%" init --quiet
if errorlevel 1 goto fail
"%GIT%" config core.longpaths true
"%GIT%" config core.autocrlf false
"%GIT%" config http.postBuffer 1048576000
"%GIT%" config user.name >nul || "%GIT%" config user.name "Mesha"
"%GIT%" config user.email >nul || "%GIT%" config user.email "mesha@localhost"
"%GIT%" remote get-url origin >nul 2>nul || "%GIT%" remote add origin "%URL%"
"%GIT%" remote set-url origin "%URL%"

echo.
echo [1/4] Проверяю репозиторий. Если появится окно входа, войдите в свой аккаунт Gitea.
set "ERR=Logs\P67PushErr.txt"
"%GIT%" --version > "%ERR%"
echo GIT=%GIT%>> "%ERR%"
"%GIT%" config --show-origin --get-all credential.helper >> "%ERR%" 2>&1
"%GIT%" config --get-all http.proxy >> "%ERR%" 2>&1
"%GIT%" ls-remote origin >> "%ERR%" 2>&1
set "RC=%ERRORLEVEL%"
echo RC=%RC%>> "%ERR%"
type "%ERR%"
if not "%RC%"=="0" echo Нет доступа к репозиторию: проверьте адрес, логин и интернет.& goto fail
"%GIT%" fetch origin
if errorlevel 1 goto fail

rem --- ветка: та, что уже есть в репозитории, иначе main
set "BR=main"
"%GIT%" show-ref --verify --quiet refs/remotes/origin/main
if not errorlevel 1 goto havebranch
"%GIT%" show-ref --verify --quiet refs/remotes/origin/master
if not errorlevel 1 set "BR=master"
:havebranch
"%GIT%" symbolic-ref HEAD refs/heads/%BR%
"%GIT%" show-ref --verify --quiet refs/remotes/origin/%BR%
if errorlevel 1 goto commit
"%GIT%" rev-parse --verify --quiet HEAD >nul
if not errorlevel 1 goto commit
rem --- в репозитории уже есть файлы: продолжаем его историю и ничего не удаляем
"%GIT%" reset --quiet origin/%BR%
"%GIT%" checkout-index --all --quiet 2>nul

:commit
rem --- незавершённые прошлые попытки откатываем к тому, что уже есть на сервере. Файлы на диске не меняются
"%GIT%" show-ref --verify --quiet refs/remotes/origin/%BR%
if not errorlevel 1 "%GIT%" reset --quiet origin/%BR%
set "BAD=Logs\P67PushBad.txt"
type nul > "%BAD%"

echo.
echo [2/4] Отправляю проект порциями...
call :part "Код, настройки, материалы" . ":(exclude)Assets/Characters" ":(exclude)Assets/Game/Textures" ":(exclude)Assets/Game/Generated" ":(exclude)Assets/Game/Island.unity" ":(exclude)Assets/Game/Resources" ":(exclude)Blender" ":(exclude)Build"
call :part "Звуки" Assets/Game/Resources
call :part "Сцена" Assets/Game/Island.unity
call :part "Остров 1" ":(glob)Assets/Game/Generated/[A-I]*"
call :part "Остров 2" Assets/Game/Generated
call :part "Текстуры 1" ":(glob)Assets/Game/Textures/[A-F]*"
call :part "Текстуры 2" ":(glob)Assets/Game/Textures/[G-P]*"
call :part "Текстуры 3" Assets/Game/Textures
for %%N in (Patient_Whisperer Patient_Bandaged Patient_Blind Patient_Crawler Patient_Tall Patient_Woman Nurse Warden Doctor Chief HeroArms) do call :part "Персонаж %%N" Assets/Characters/%%N
call :part "Префабы персонажей" Assets/Characters
for %%N in (Patient_Whisperer Patient_Bandaged Patient_Blind Patient_Crawler Patient_Tall Patient_Woman Nurse Warden Doctor Chief HeroArms) do call :part "Blender %%N" Blender/%%N.blend

echo.
echo [3/4] Отправляю сборку игры...
call :part "Сборка: библиотеки" ":(glob)Build/*/Managed/**" ":(glob)Build/*/Plugins/**" Build/MonoBleedingEdge Build/D3D12
call :part "Сборка: движок" ":(glob)Build/*.dll" ":(glob)Build/*.exe"
call :part "Сборка: данные" ":(glob)Build/*/level*" ":(glob)Build/*/global*" ":(glob)Build/*/Resources/**" ":(glob)Build/*/resources*" ":(glob)Build/*/*.json" ":(glob)Build/*/*.info" ":(glob)Build/*/*.config"
call :part "Сборка: сцена и модели" ":(glob)Build/*/sharedassets0.assets"
call :tex                          

echo.
"%GIT%" status -sb > Logs\P67PushState.txt
"%GIT%" log --oneline -45 >> Logs\P67PushState.txt
for %%S in ("%BAD%") do if %%~zS GTR 0 goto partial
echo [4/4] ГОТОВО. Проект и сборка в репозитории:
echo https://gitea.ktk-45.ru/Mesha/--------67
echo ok> Logs\P67Push.txt
pause
exit /b 0

:partial
echo [4/4] Отправлено всё, кроме этих частей. Сервер их не принял:
type "%BAD%"
echo partial> Logs\P67Push.txt
pause
exit /b 1

rem --- порция: добавить, сохранить, отправить. Если не ушла, откатить и идти дальше
:part
set "NAME=%~1"
set "SPEC="
:collect
shift
if "%~1"=="" goto send
set "SPEC=%SPEC% "%~1""
goto collect
:send
echo --- %NAME%
>> "%ERR%" echo --- %NAME%
"%GIT%" add --all -- %SPEC% 2>> "%ERR%"
"%GIT%" diff --cached --quiet
if not errorlevel 1 goto :eof
"%GIT%" commit --quiet -m "%NAME%" >> "%ERR%" 2>&1
"%GIT%" push -u origin %BR% >> "%ERR%" 2>&1
if not errorlevel 1 goto :eof
echo     не отправлено
>> "%BAD%" echo %NAME%
"%GIT%" show-ref --verify --quiet refs/remotes/origin/%BR%
if not errorlevel 1 "%GIT%" reset --quiet origin/%BR%
goto :eof

:fail
echo.
echo НЕ ПОЛУЧИЛОСЬ. Сделайте снимок этого окна и отправьте его Claude.
echo fail> Logs\P67Push.txt
pause
exit /b 1

rem --- файл текстур больше, чем сервер принимает за раз: режем на куски по 20 МБ, Play.bat их склеит
:tex
powershell -NoProfile -Command "$ErrorActionPreference='Stop'; $f=(Get-ChildItem Build -Recurse -Filter 'sharedassets0.assets.resS' | Select-Object -First 1).FullName; $d=Join-Path (Resolve-Path Build).Path 'parts'; if(Test-Path $d){Remove-Item $d -Recurse}; [void](New-Item $d -ItemType Directory); $s=[IO.File]::OpenRead($f); $b=New-Object byte[] 20971520; $i=0; while(($n=$s.Read($b,0,$b.Length)) -gt 0){$o=[IO.File]::Create((Join-Path $d ('tex{0:d3}.bin' -f $i))); $o.Write($b,0,$n); $o.Close(); $i++}; $s.Close()" 2>> "%ERR%"
for %%P in (Build\parts\*.bin) do call :part "Сборка: текстуры, кусок %%~nP" Build/parts/%%~nxP
call :part "Сборка: запуск игры" Build
goto :eof
