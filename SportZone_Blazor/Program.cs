using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.Extensions.Options;
using SportZone_Blazor;
using SportZone_Blazor.Options;
using SportZone_Blazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services
    .AddOptions<ApiOptions>()
    .Bind(builder.Configuration.GetSection(ApiOptions.SectionName))
    .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _), "Api:BaseUrl must be absolute.");

builder.Services
    .AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName));

builder.Services.AddAuthorizationCore();

builder.Services.AddScoped(sp =>
{
    var options = sp.GetRequiredService<IOptions<ApiOptions>>().Value;
    return new HttpClient
    {
        BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute)
    };
});

builder.Services.AddScoped<ITokenStore, TokenStore>();
builder.Services.AddScoped<ApiAuthenticationStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<ApiAuthenticationStateProvider>());
builder.Services.AddScoped<IApiClient, ApiClient>();
builder.Services.AddScoped<IFacilityService, FacilityService>();
builder.Services.AddScoped<SportZone_Blazor.Services.IFieldService, SportZone_Blazor.Services.FieldService>();
builder.Services.AddScoped<IServiceCatalog, ServiceCatalog>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IBookingSimulationService, BookingSimulationService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IRegisterService, RegisterService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IToastService, ToastService>();
builder.Services.AddScoped<IFacilityManagementService, FacilityManagementService>();
builder.Services.AddScoped<IServiceManagementService, ServiceManagementService>();
builder.Services.AddScoped<IStaffManagementService, StaffManagementService>();
builder.Services.AddScoped<IFieldPricingManagementService, FieldPricingManagementService>();
builder.Services.AddScoped<IDiscountManagementService, DiscountManagementService>();
builder.Services.AddScoped<IRegulationFacilityManagementService, RegulationFacilityManagementService>();
        builder.Services.AddScoped<IRegulationSystemManagementService, RegulationSystemManagementService>();
        builder.Services.AddScoped<IAdminManagementService, AdminManagementService>();
        builder.Services.AddScoped<IOrderManagementService, OrderManagementService>();
        builder.Services.AddScoped<IRevenueManagementService, RevenueManagementService>();
        builder.Services.AddScoped<IFieldManagementService, FieldManagementService>();
        builder.Services.AddScoped<ICategoryFieldService, CategoryFieldService>();
        builder.Services.AddScoped<IFieldBookingScheduleService, FieldBookingScheduleService>();
        builder.Services.AddScoped<IFieldBookingScheduleManagementService, FieldBookingScheduleManagementService>();
        builder.Services.AddScoped<IBookingService, BookingService>();

await builder.Build().RunAsync();
