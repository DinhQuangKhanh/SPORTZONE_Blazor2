# Script đơn giản để tạo tài khoản Admin
# Sử dụng: .\create-admin-simple.ps1

$apiUrl = "https://localhost:7057/api/Setup/create-admin"

# Thông tin admin - bạn có thể thay đổi ở đây
$adminEmail = "admin2@sportzone.com"
$adminPassword = "Admin@123456"
$adminName = "Administrator"
$adminPhone = "0901234568"

# Bỏ qua SSL certificate validation
if (-not ([System.Management.Automation.PSTypeName]'ServerCertificateValidationCallback').Type) {
    $certCallback = @"
        using System;
        using System.Net;
        using System.Net.Security;
        using System.Security.Cryptography.X509Certificates;
        public class ServerCertificateValidationCallback
        {
            public static void Ignore()
            {
                ServicePointManager.ServerCertificateValidationCallback += 
                    delegate (Object obj, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors) { return true; };
            }
        }
"@
    Add-Type $certCallback
}
[ServerCertificateValidationCallback]::Ignore()

# Tạo request body
$body = @{
    email = $adminEmail
    password = $adminPassword
    name = $adminName
    phone = $adminPhone
} | ConvertTo-Json

Write-Host "`n=== TẠO TÀI KHOẢN ADMIN ===" -ForegroundColor Cyan
Write-Host "Email: $adminEmail" -ForegroundColor Yellow
Write-Host "Password: $adminPassword" -ForegroundColor Yellow
Write-Host "Name: $adminName" -ForegroundColor Yellow
Write-Host "Phone: $adminPhone" -ForegroundColor Yellow
Write-Host ""

try {
    $psVersion = $PSVersionTable.PSVersion.Major
    if ($psVersion -ge 6) {
        $response = Invoke-RestMethod -Uri $apiUrl -Method Post -ContentType "application/json" -Body $body -SkipCertificateCheck
    } else {
        $response = Invoke-RestMethod -Uri $apiUrl -Method Post -ContentType "application/json" -Body $body
    }
    
    if ($response.success) {
        Write-Host "✅ THÀNH CÔNG!" -ForegroundColor Green
        Write-Host "   UserId: $($response.data.userId)" -ForegroundColor Green
        Write-Host "   Email: $($response.data.email)" -ForegroundColor Green
        Write-Host "   Name: $($response.data.name)" -ForegroundColor Green
        Write-Host "   RoleId: $($response.data.roleId)" -ForegroundColor Green
        Write-Host "`n📝 Thông tin đăng nhập:" -ForegroundColor Cyan
        Write-Host "   Email: $adminEmail" -ForegroundColor White
        Write-Host "   Password: $adminPassword" -ForegroundColor White
    }
} catch {
    Write-Host "`n❌ LỖI: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.ErrorDetails.Message) {
        $errorObj = $_.ErrorDetails.Message | ConvertFrom-Json -ErrorAction SilentlyContinue
        if ($errorObj) {
            Write-Host "   Chi tiết: $($errorObj.message)" -ForegroundColor Red
        } else {
            Write-Host "   Response: $($_.ErrorDetails.Message)" -ForegroundColor Red
        }
    }
    if ($_.Exception.Response) {
        try {
            $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
            $responseBody = $reader.ReadToEnd()
            $reader.Close()
            Write-Host "   Response Body: $responseBody" -ForegroundColor Red
            $errorObj = $responseBody | ConvertFrom-Json -ErrorAction SilentlyContinue
            if ($errorObj -and $errorObj.message) {
                Write-Host "   Message: $($errorObj.message)" -ForegroundColor Red
            }
        } catch {
            Write-Host "   Status: $($_.Exception.Response.StatusCode)" -ForegroundColor Red
        }
    }
    Write-Host "`n💡 Đảm bảo API đang chạy tại https://localhost:7057" -ForegroundColor Yellow
    Write-Host "   Chạy: dotnet run --project SportZone_API/SportZone_API.csproj" -ForegroundColor Yellow
}

