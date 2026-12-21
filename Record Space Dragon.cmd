@echo off
setlocal
rem Build, exercise and record one private development playthrough.
call "%~dp0Start Space Dragon.cmd" -Smoke -Movie -OpenReview %*
exit /b %errorlevel%
