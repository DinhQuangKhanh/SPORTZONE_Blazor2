# PowerShell script để tạo tài khoản Admin
# Chạy script này sau khi API đã start
# Tương thích với PowerShell 5.1 và PowerShell 7+

$apiUrl = "https://localhost:7057/api/Setup/create-admin"
$apiBaseUrl = "https://localhost:7057"

# Kiểm tra API có đang chạy không
Write-Host "Đang kiểm tra kết nối đến API..." -ForegroundColor Yellow
try {
    # Thử kết nối HTTP đơn giản trước
    $testUrl = "https://localhost:7057/swagger"
    $testRequest = [System.Net.WebRequest]::Create($testUrl)
    $testRequest.Timeout = 3000
    $testRequest.Method = "GET"
    try {
        $testResponse = $testRequest.GetResponse()
        $testResponse.Close()
        Write-Host "✅ API đang chạy!" -ForegroundColor Green
    }
    catch {
        Write-Host "`n❌ Không thể kết nối đến API tại https://localhost:7057" -ForegroundColor Red
        Write-Host "`nVui lòng:" -ForegroundColor Yellow
        Write-Host "   1. Mở một cửa sổ PowerShell/Terminal KHÁC" -ForegroundColor Yellow
        Write-Host "   2. Chạy: dotnet run --project SportZone_API/SportZone_API.csproj" -ForegroundColor Yellow
        Write-Host "   3. Đợi đến khi thấy 'Now listening on: https://localhost:7057'" -ForegroundColor Yellow
        Write-Host "   4. Sau đó chạy lại script này" -ForegroundColor Yellow
        Write-Host "`nHoặc chạy: .\start-api.ps1" -ForegroundColor Cyan
        exit 1
    }
}
catch {
    Write-Host "`n⚠️  Không thể kiểm tra kết nối. Đảm bảo API đang chạy tại https://localhost:7057" -ForegroundColor Yellow
    Write-Host "   Chạy API bằng: dotnet run --project SportZone_API/SportZone_API.csproj" -ForegroundColor Yellow
}

# Bỏ qua SSL certificate validation (cho PowerShell 5.1)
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
                    delegate
                    (
                        Object obj, 
                        X509Certificate certificate, 
                        X509Chain chain, 
                        SslPolicyErrors errors
                    )
                    {
                        return true;
                    };
            }
        }
"@
    Add-Type $certCallback
}
[ServerCertificateValidationCallback]::Ignore()

# Thông tin admin cần tạo
$adminData = @{
    email = "admin@sportzone.com"
    password = "Admin@123456"
    name = "System Administrator"
    phone = "0901234567"
} | ConvertTo-Json

Write-Host "`nĐang tạo tài khoản Admin..." -ForegroundColor Yellow
Write-Host "Email: admin@sportzone.com" -ForegroundColor Cyan
Write-Host "Password: Admin@123456" -ForegroundColor Cyan
Write-Host ""

try {
    # Kiểm tra PowerShell version để sử dụng tham số phù hợp
    $psVersion = $PSVersionTable.PSVersion.Major
    if ($psVersion -ge 6) {
        # PowerShell Core 6.0+ hoặc PowerShell 7+
        $response = Invoke-RestMethod -Uri $apiUrl `
            -Method Post `
            -ContentType "application/json" `
            -Body $adminData `
            -SkipCertificateCheck
    }
    else {
        # PowerShell 5.1 - đã bỏ qua SSL validation ở trên
        $response = Invoke-RestMethod -Uri $apiUrl `
            -Method Post `
            -ContentType "application/json" `
            -Body $adminData
    }
    
    if ($response.success) {
        Write-Host "`n✅ Tạo tài khoản Admin thành công!" -ForegroundColor Green
        Write-Host "   UserId: $($response.data.userId)" -ForegroundColor Green
        Write-Host "   Email: $($response.data.email)" -ForegroundColor Green
        Write-Host "   Name: $($response.data.name)" -ForegroundColor Green
        Write-Host "   RoleId: $($response.data.roleId)" -ForegroundColor Green
        Write-Host "`nBạn có thể đăng nhập với:" -ForegroundColor Yellow
        Write-Host "   Email: admin@sportzone.com" -ForegroundColor White
        Write-Host "   Password: Admin@123456" -ForegroundColor White
    }
}
catch {
    Write-Host "`n❌ Lỗi khi tạo tài khoản Admin:" -ForegroundColor Red
    
    if ($_.Exception.Message -like "*Unable to connect*" -or $_.Exception.Message -like "*remote server*") {
        Write-Host "   Không thể kết nối đến API server!" -ForegroundColor Red
        Write-Host "   Vui lòng kiểm tra:" -ForegroundColor Yellow
        Write-Host "   1. API có đang chạy không? (https://localhost:7057)" -ForegroundColor Yellow
        Write-Host "   2. Port 7057 có bị chặn không?" -ForegroundColor Yellow
        Write-Host "   3. Chạy API bằng: dotnet run --project SportZone_API/SportZone_API.csproj" -ForegroundColor Yellow
    }
    else {
        Write-Host "   $($_.Exception.Message)" -ForegroundColor Red
        
        if ($_.ErrorDetails.Message) {
            try {
                $errorObj = $_.ErrorDetails.Message | ConvertFrom-Json
                Write-Host "   Message: $($errorObj.message)" -ForegroundColor Red
            }
            catch {
                Write-Host "   Response: $($_.ErrorDetails.Message)" -ForegroundColor Red
            }
        }
        elseif ($_.Exception.Response) {
            try {
                $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
                $responseBody = $reader.ReadToEnd()
                Write-Host "   Response: $responseBody" -ForegroundColor Red
            }
            catch {
                Write-Host "   Status: $($_.Exception.Response.StatusCode)" -ForegroundColor Red
            }
        }
    }
}

