# Troubleshooting "Failed to fetch" Error in Blazor WASM

## Common Causes

### 1. **CORS Configuration Mismatch** ⚠️ (MOST COMMON)

The Blazor app runs on different ports than what the API allows:

- **Blazor App Ports**: `https://localhost:7204` or `http://localhost:5028`
- **API CORS Allowed**: Must include these URLs

**Solution**: The API's `appsettings.Development.json` has been updated to include:
```json
"Cors": {
  "AllowedOrigins": [
    "https://localhost:7204",
    "http://localhost:5028",
    // ... other origins
  ]
}
```

**Action**: Restart the API server after changing CORS settings.

### 2. **API Not Running**

Ensure the SportZone API is running on `https://localhost:7057`.

**Check**:
```bash
cd SportZone_API
dotnet run --launch-profile https
```

Verify it's accessible at: https://localhost:7057/swagger

### 3. **SSL Certificate Issues**

When using HTTPS, browsers may block requests to self-signed certificates.

**Solution**:
- Click "Advanced" in the browser warning
- Click "Proceed to localhost (unsafe)"
- Or use HTTP instead of HTTPS for development

### 4. **Wrong API Base URL**

Check `SportZone_Blazor/wwwroot/appsettings.json`:
```json
{
  "Api": {
    "BaseUrl": "https://localhost:7057/"
  }
}
```

Ensure this matches your API's actual URL.

### 5. **CORS Middleware Order**

The API middleware order is critical:
1. ✅ CORS (UseCors) - **MUST be before UseHttpsRedirection**
2. UseStaticFiles
3. UseHttpsRedirection
4. UseRouting
5. UseAuthentication
6. UseAuthorization

This has been fixed in `Program.cs`.

### 6. **Network/Firewall Blocking**

Check if:
- Windows Firewall is blocking localhost connections
- Antivirus software is interfering
- Proxy settings are incorrect

## Quick Fix Checklist

1. ✅ **Restart API** after CORS changes
2. ✅ **Verify API is running** on port 7057
3. ✅ **Check browser console** for detailed error messages
4. ✅ **Try HTTP instead of HTTPS** if certificate issues persist
5. ✅ **Clear browser cache** and reload the Blazor app
6. ✅ **Verify both apps are running** simultaneously

## Debug Steps

1. Open browser DevTools (F12)
2. Go to Network tab
3. Try to make a request (e.g., login)
4. Check the failed request:
   - Status: Should show CORS error if CORS is the issue
   - Response headers: Look for `Access-Control-Allow-Origin`
   - Request URL: Verify it matches API base URL

## Test CORS is Working

In browser console on Blazor app:
```javascript
fetch('https://localhost:7057/api/Facility', {
  method: 'GET',
  headers: {
    'Content-Type': 'application/json'
  }
})
.then(r => r.json())
.then(console.log)
.catch(console.error);
```

If you see a CORS error, the API CORS configuration needs adjustment.

## Still Not Working?

1. Temporarily allow all origins in API (development only):
   ```csharp
   // In Program.cs - Development only!
   policy.AllowAnyOrigin()
         .AllowAnyHeader()
         .AllowAnyMethod();
   ```

2. Check API logs for detailed error messages
3. Verify both projects are using the same configuration (Development vs Production)

