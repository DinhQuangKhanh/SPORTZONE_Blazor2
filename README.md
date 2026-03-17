# SportZone Monorepo

This workspace now bundles three deliverables:

- `SportZone_API`: ASP.NET Core 8 backend that exposes booking/facility/service endpoints.
- `SportZone_Portal`: Original React + Vite client (reference implementation).
- `SportZone_Blazor`: **New** Blazor WebAssembly front-end that consumes `SportZone_API` and mirrors the original portal routes.

## Getting Started

1. Restore and run the API:
   ```bash
   cd SportZone_API
   dotnet restore
   dotnet run --launch-profile https
   ```
   The default HTTPS url is `https://localhost:7057`.

2. In a separate terminal launch the Blazor app:
   ```bash
   cd SportZone_Blazor
   dotnet restore
   dotnet watch
   ```

3. Update `SportZone_Blazor/wwwroot/appsettings*.json` if your API runs on a different port or host.

## SportZone_Blazor Highlights

- `Options/ApiOptions.cs`: centralised configuration for API endpoints and static asset base urls.
- `Options/JwtOptions.cs`: declares login/logout endpoints that the Blazor client uses to obtain JWT tokens.
- `Services/`: strongly typed HttpClient wrappers (`FacilityService`, `ServiceCatalog`, `DashboardService`, `BookingSimulationService`).
- `Pages/`: replacements for the legacy React routes (home dashboard, facility listing & detail, bookings, services, payments, management hub…).
- `Components/`: reusable UI pieces (loading indicator, facility/service cards, status badge).
- `wwwroot/appsettings.json`: declares the API base url used at runtime; no secrets are embedded.

## Authentication

The new Blazor client can authenticate against `SportZone_API`:

- Use `/login` to post credentials to `api/Authentication/Login`. Tokens are stored in `localStorage` through `TokenStore`.
- `ApiAuthenticationStateProvider` keeps `AuthorizeView` / `[Authorize]` aware of the token state and automatically clears expired tokens.
- Every outgoing request issued through `IApiClient` now adds the `Authorization: Bearer <token>` header, allowing pages like `FacilityDetail` to call protected endpoints.
- Use the header’s `Đăng xuất` action (or call `IAuthService.LogoutAsync`) to revoke the token and clear the local store.

## Recent Updates

### JWT Authentication ✅
- Implemented `IAuthService`, `ITokenStore`, and `ApiAuthenticationStateProvider`
- Login/logout flows with localStorage token persistence
- Bearer token auto-injection via enhanced `ApiClient`
- Protected routes with `[Authorize]` and `<AuthorizeView>`
- User identity displayed in header with logout button

### Shared DTO Library ✅
- Created `SportZone.Shared` (net8.0) class library
- All common DTOs (Facility, Service, Staff, Booking, Auth, VNPay) moved to shared namespace
- Both API and Blazor reference the shared project
- Validation attributes and serialization rules unified

### Management Pages with Full CRUD ✅
- **Facility Manager** (`/facility-manager`): Create, update, delete facilities with validation
- **Service Manager** (`/service-manager`): Full CRUD for services with facility filtering
- **Staff Manager** (`/staff-manager`): Employee management with role assignment
- Reusable components: `Modal`, `ConfirmDialog`, `ToastContainer`, `DataTable`
- Optimistic UI updates with real-time toast notifications
- All forms leverage `EditForm` + `DataAnnotationsValidator` from shared DTOs

## Next Steps

- Implement booking/order management pages with schedule integration
- Add field management with pricing rules
- Build financial reports and revenue analytics dashboard
- Integrate image upload for facilities, services, and staff profiles
- Add pagination and advanced filtering to management tables