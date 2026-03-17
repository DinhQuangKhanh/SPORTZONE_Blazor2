# Script để start API server
# Chạy script này trước khi tạo admin account

Write-Host "Đang khởi động API server..." -ForegroundColor Yellow
Write-Host "API sẽ chạy tại: https://localhost:7057" -ForegroundColor Cyan
Write-Host "Nhấn Ctrl+C để dừng server`n" -ForegroundColor Yellow

Set-Location $PSScriptRoot
dotnet run --project SportZone_API/SportZone_API.csproj

