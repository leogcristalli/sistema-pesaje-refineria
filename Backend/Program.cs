
using System.Text;
using Backend.Auth;
using Backend.Data;
using Backend.Hardware;
using Backend.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// La connection string vive en user-secrets (dotnet user-secrets set "ConnectionStrings:DefaultConnection" "...")
// o en appsettings.Development.json; nunca en appsettings.json.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Falta ConnectionStrings:DefaultConnection. Configurala con: " +
        "dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" " +
        "\"Server=.\\SQLEXPRESS;Database=BalanzaCILP;Trusted_Connection=True;TrustServerCertificate=True\"");

// Clave de firma del JWT: solo en user-secrets (nunca en appsettings.json ni en el código).
var claveJwt = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(claveJwt) || Encoding.UTF8.GetByteCount(claveJwt) < 32)
    throw new InvalidOperationException(
        "Falta Jwt:Key (al menos 32 caracteres). Configurala con: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<clave aleatoria de 32 caracteres o más>\" --project Backend");

// Auditoría: cada conexión de EF registra el usuario logueado con dbo.pr_context_save.
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<AuditoriaInterceptor>();
builder.Services.AddDbContext<AppDbContext>((servicios, options) => options
    .UseSqlServer(connectionString)
    .AddInterceptors(servicios.GetRequiredService<AuditoriaInterceptor>()));

// Device Connector: simulado por defecto. Para hardware real, implementar IDeviceConnector
// y registrarlo cuando Hardware:Modo sea "Real".
var modoHardware = builder.Configuration.GetValue<string>("Hardware:Modo") ?? "Simulado";
if (modoHardware.Equals("Simulado", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddSingleton<IDeviceConnector, SimulatedDeviceConnector>();
else if (modoHardware.Equals("Imagen", StringComparison.OrdinalIgnoreCase))
    // Cámara OCR real alimentada por imágenes (carpeta de capturas + Tesseract); la báscula sigue simulada.
    builder.Services.AddSingleton<IDeviceConnector>(servicios => new ImagenDeviceConnector(
        new SimulatedDeviceConnector(),
        Path.GetFullPath(builder.Configuration["Hardware:Imagen:Carpeta"] ?? "camaras", builder.Environment.ContentRootPath),
        Path.GetFullPath(builder.Configuration["Hardware:Imagen:Tessdata"] ?? "tessdata", builder.Environment.ContentRootPath),
        servicios.GetRequiredService<ILogger<ImagenDeviceConnector>>()));
else
    throw new InvalidOperationException("Hardware:Modo = \"" + modoHardware + "\" no tiene un conector registrado. Use \"Simulado\" o \"Imagen\".");

builder.Services.AddSingleton<RegistroLecturas>();

// Doble factor de autenticación (TOTP): cifrado del secreto y límite de intentos (ver AuthController).
builder.Services.AddSingleton<ProtectorTotp>();
builder.Services.AddMemoryCache();

// Autenticación con JWT (lo emite AuthController). Los claims se usan con su nombre corto
// (sub, name, role, punto): ver Backend/Auth/Permisos.cs.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt)),
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimsCilp.IdRed,
            RoleClaimType = ClaimsCilp.Rol
        };
    });

// Todos los endpoints exigen usuario logueado salvo los marcados con [AllowAnonymous] (el login).
// Los permisos por pantalla los controla [Permiso] en cada controller.
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ForeignKeyConflictHandler>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend",
        policy =>
        {
            policy.WithOrigins("http://localhost:5173")
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
});

var app = builder.Build();

// Sincronización de imágenes de patentes al iniciar el backend.
if (modoHardware.Equals("Imagen", StringComparison.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var carpetaCamaras = Path.GetFullPath(
        builder.Configuration["Hardware:Imagen:Carpeta"] ?? "camaras",
        app.Environment.ContentRootPath);

    Directory.CreateDirectory(carpetaCamaras);

    var patentes = await db.Vehiculos
        .AsNoTracking()
        .Where(v => v.Activo && !string.IsNullOrWhiteSpace(v.PatenteChasis))
        .Select(v => v.PatenteChasis.Trim().ToUpper())
        .Distinct()
        .ToListAsync();

    // Verifica y genera las imágenes correspondientes a las patentes actuales.
    GeneradorPatente.AsegurarTodas(patentes, carpetaCamaras);

    Console.WriteLine(
        $"[Patentes] Sincronización completada. Imágenes verificadas: {patentes.Count}.");
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
