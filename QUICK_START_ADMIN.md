# Hướng dẫn nhanh: Tạo tài khoản Admin

## ⚠️ BƯỚC 1: Khởi động API Server (BẮT BUỘC)

**Mở một cửa sổ PowerShell/Terminal mới** và chạy:

```powershell
cd SportZone_API
dotnet run
```

**HOẶC** chạy script:

```powershell
.\start-api.ps1
```

**Đợi đến khi thấy:**
```
Now listening on: https://localhost:7057
Application started. Press Ctrl+C to shut down.
```

✅ **Khi thấy dòng này, API đã sẵn sàng!**

---

## ⚠️ BƯỚC 2: Tạo Admin Account

**Mở một cửa sổ PowerShell/Terminal KHÁC** (giữ API đang chạy ở cửa sổ đầu tiên) và chạy:

```powershell
.\create-admin.ps1
```

---

## Hoặc dùng Postman/Thunder Client (Không cần script)

1. **Đảm bảo API đang chạy** tại `https://localhost:7057`
2. Mở Postman hoặc Thunder Client
3. Tạo request mới:
   - **Method:** `POST`
   - **URL:** `https://localhost:7057/api/Setup/create-admin`
   - **Headers:** 
     - Key: `Content-Type`
     - Value: `application/json`
   - **Body:** Chọn `raw` và `JSON`, sau đó paste:
   ```json
   {
     "email": "admin@sportzone.com",
     "password": "Admin@123456",
     "name": "System Administrator",
     "phone": "0901234567"
   }
   ```
4. Click **Send**

---

## Thông tin đăng nhập sau khi tạo:

- **Email:** admin@sportzone.com
- **Password:** Admin@123456

---

## Lưu ý:

- API **PHẢI** đang chạy trước khi tạo admin
- Nếu gặp lỗi "Unable to connect", kiểm tra:
  1. API có đang chạy không? (xem cửa sổ terminal đầu tiên)
  2. Port 7057 có bị chặn không?
  3. Thử mở browser và vào: `https://localhost:7057/swagger` để kiểm tra API

