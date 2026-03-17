# Hướng dẫn tạo tài khoản Admin

## ⚠️ QUAN TRỌNG: Đảm bảo API đang chạy!

Trước khi tạo admin, bạn **PHẢI** khởi động API server:

```powershell
# Cách 1: Chạy script
.\start-api.ps1

# Cách 2: Chạy trực tiếp
dotnet run --project SportZone_API/SportZone_API.csproj
```

API sẽ chạy tại: **https://localhost:7057**

---

## Cách 1: Sử dụng PowerShell Script (Khuyến nghị)

Sau khi API đã chạy, chạy script:

```powershell
.\create-admin.ps1
```

Script sẽ tự động:
- Kiểm tra kết nối đến API
- Tạo tài khoản admin
- Hiển thị thông tin đăng nhập

---

## Cách 2: Sử dụng API Endpoint trực tiếp

Sau khi API đã chạy, bạn có thể gọi endpoint sau để tạo tài khoản Admin:

**Endpoint:** `POST https://localhost:7057/api/Setup/create-admin`

**Request Body (JSON):**
```json
{
  "email": "admin@sportzone.com",
  "password": "Admin@123456",
  "name": "System Administrator",
  "phone": "0901234567"
}
```

**Ví dụ sử dụng curl (Windows):**
```bash
curl -X POST https://localhost:7057/api/Setup/create-admin ^
  -H "Content-Type: application/json" ^
  -d "{\"email\":\"admin@sportzone.com\",\"password\":\"Admin@123456\",\"name\":\"System Administrator\",\"phone\":\"0901234567\"}" ^
  -k
```

**Lưu ý:** Tham số `-k` để bỏ qua SSL certificate validation

**Hoặc sử dụng Postman/Thunder Client:**
- Method: POST
- URL: `https://localhost:7057/api/Setup/create-admin`
- Headers: `Content-Type: application/json`
- Body (raw JSON):
```json
{
  "email": "admin@sportzone.com",
  "password": "Admin@123456",
  "name": "System Administrator",
  "phone": "0901234567"
}
```

## Cách 2: Sử dụng PowerShell Script (Khuyến nghị)

Chạy script `create-admin.ps1` đã được tạo sẵn:

```powershell
.\create-admin.ps1
```

Script này tự động xử lý SSL certificate và tương thích với cả PowerShell 5.1 và PowerShell 7+.

## Lưu ý:

1. **Email phải chưa tồn tại** trong hệ thống
2. **Password** nên có ít nhất 6 ký tự (khuyến nghị: 10+ ký tự, có chữ hoa, chữ thường, số và ký tự đặc biệt)
3. **RoleId = 3** là Admin (theo định nghĩa trong AuthService)
4. Endpoint này **không cần authentication** (AllowAnonymous) nên chỉ nên dùng trong development hoặc setup lần đầu
5. Sau khi tạo xong, bạn có thể đăng nhập với email và password đã tạo

## Thông tin tài khoản mặc định (nếu muốn):

- **Email:** admin@sportzone.com
- **Password:** Admin@123456
- **Name:** System Administrator
- **Phone:** 0901234567

