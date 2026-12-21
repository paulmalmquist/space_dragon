@echo off
setlocal
rem The review uses an isolated save. Only open the local gallery after all checks pass.
call "%~dp0Start Space Dragon.cmd" -Smoke -OpenReview %*
exit /b %errorlevel%
