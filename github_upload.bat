@echo off
setlocal
chcp 866 >nul
cd /d "%~dp0"
title Пациент 67: отправка на GitHub
set "URL=https://github.com/mesalkinzena401-arch/-67.git"
set "ERR=Logs\P67GitHubErr.txt"
set "RES=Logs\P67GitHub.txt"
echo run> "%RES%"

set "GIT="
for /f "delims=" %%G in ('where git 2^>nul') do if not defined GIT set "GIT=%%G"
if not defined GIT if exist "%ProgramFiles%\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Git\cmd\git.exe"
if not defined GIT for %%V in (18 2022) do for %%E in (Community Professional Enterprise) do if exist "%ProgramFiles%\Microsoft Visual Studio\%%V\%%E\Common7\IDE\CommonExtensions\Microsoft\TeamFoundation\Team Explorer\Git\cmd\git.exe" set "GIT=%ProgramFiles%\Microsoft Visual Studio\%%V\%%E\Common7\IDE\CommonExtensions\Microsoft\TeamFoundation\Team Explorer\Git\cmd\git.exe"
if not defined GIT echo Git не найден.& goto fail
"%GIT%" --version > "%ERR%"
"%GIT%" init --quiet
"%GIT%" config core.longpaths true
"%GIT%" config core.autocrlf false
"%GIT%" config user.name >nul || "%GIT%" config user.name "Mesha"
"%GIT%" config user.email >nul || "%GIT%" config user.email "mesha@localhost"
"%GIT%" remote get-url github >nul 2>nul || "%GIT%" remote add github "%URL%"
"%GIT%" remote set-url github "%URL%"

echo [1/3] Подключаюсь к GitHub...
"%GIT%" fetch github >> "%ERR%" 2>&1
if errorlevel 1 goto fail

echo [2/3] Сохраняю проект и сборку порциями...
rem --- всё, что уже лежит на GitHub или Gitea, остаётся; несохранённое на серверах делим заново
set "BASE="
"%GIT%" show-ref --verify --quiet refs/remotes/origin/main
if not errorlevel 1 set "BASE=origin/main"
"%GIT%" show-ref --verify --quiet refs/remotes/github/main
if errorlevel 1 goto based
"%GIT%" merge-base --is-ancestor github/main HEAD
if errorlevel 1 goto foreign
if not defined BASE set "BASE=github/main"
if not "%BASE%"=="origin/main" goto based
"%GIT%" merge-base --is-ancestor origin/main github/main
if not errorlevel 1 set "BASE=github/main"
:based
if defined BASE "%GIT%" reset --quiet %BASE%
call :save "Проект: обновления" . ":(exclude)Build"
call :save "Сборка: текстуры" ":(glob)Build/*/*.resS"
call :save "Сборка: сцена и модели" ":(glob)Build/*/sharedassets0.assets"
call :save "Сборка: остальное" Build

"%GIT%" show-ref --verify --quiet refs/remotes/github/main
if errorlevel 1 ("%GIT%" rev-list --reverse HEAD > Logs\P67Commits.txt) else ("%GIT%" rev-list --reverse github/main..HEAD > Logs\P67Commits.txt)
set /a ALL=0
for /f %%C in (Logs\P67Commits.txt) do set /a ALL+=1
echo [3/3] Отправляю порций: %ALL%. Не закрывайте окно.
set /a N=0
for /f %%C in (Logs\P67Commits.txt) do call :send %%C || goto fail

"%GIT%" ls-remote github refs/heads/main > "%RES%"
"%GIT%" log --oneline -1 >> "%RES%"
"%GIT%" status -s >> "%RES%"
echo ok>> "%RES%"
echo.
echo ГОТОВО: https://github.com/mesalkinzena401-arch/-67
pause
exit /b 0

:foreign
echo На GitHub есть чужие изменения, которых нет на компьютере.>> "%ERR%"
goto fail

:save
set "NAME=%~1"
set "SPEC="
:collect
shift
if "%~1"=="" goto dosave
set "SPEC=%SPEC% "%~1""
goto collect
:dosave
"%GIT%" add --all -- %SPEC% 2>> "%ERR%"
"%GIT%" diff --cached --quiet
if errorlevel 1 "%GIT%" commit --quiet -m "%NAME%" >> "%ERR%" 2>&1
exit /b 0

:send
set /a N+=1
set /a TRY=0
:again
set /a TRY+=1
echo   %N% из %ALL%, попытка %TRY%
>> "%ERR%" echo --- %N% из %ALL%, попытка %TRY%
"%GIT%" push github %1:refs/heads/main >> "%ERR%" 2>&1
if not errorlevel 1 exit /b 0
if %TRY% GEQ 4 exit /b 1
ping -n 6 127.0.0.1 >nul
goto again

:fail
echo.
echo НЕ ПОЛУЧИЛОСЬ. Текст ошибки:
type "%ERR%"
echo fail> "%RES%"
pause
exit /b 1
