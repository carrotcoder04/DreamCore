#!/bin/bash
# Build bản chạy Linux (giống build.sh của MTS, bỏ phần git push).
# Dùng: cd Server/DreamCore && ./build.sh  -> kết quả ở Server/DreamCore/bin/Publish
set -e
OUT_DIR="./bin/Publish"
echo "===> Restore"
dotnet restore ../DreamCore.slnx -r linux-x64
echo "===> Publish"
dotnet publish DreamCore.csproj --no-restore -c Release -r linux-x64 --no-self-contained -o "$OUT_DIR"
echo "===> Done: $OUT_DIR"
echo "Chạy trên server:  ASPNETCORE_ENVIRONMENT=Production dotnet DreamCore.dll"
