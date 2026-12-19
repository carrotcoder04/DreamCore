@echo off
rem Windows:  dev setup ^| server ^| server --mysql ^| db ^| test ^| migration ^<Ten^> ^| unity [thu-muc]
cd /d "%~dp0"
dotnet run tools/dev.cs -- %*
