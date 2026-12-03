#region Using Directives

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ShippingManagementSystem.Application.Exptions;
using ShippingManagementSystem.Application.Filters;
using ShippingManagementSystem.Application.Helper;
using ShippingManagementSystem.Application.Services.ExternalServices.EmailServices;
using ShippingManagementSystem.Application.Settings;
using ShippingManagementSystem.Application.UnitOfWork;
using ShippingManagementSystem.Domain.Interfaces;
using ShippingManagementSystem.Domain.UserTypes;
using ShippingManagementSystem.Infrastructure.Data;
using ShippingManagementSystem.Web.Swagger.Filter;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Reflection;
using System.Text;

#endregion

#region Create Builder

var builder = WebApplication.CreateBuilder(args);

#endregion

#region Services

#region API Configration

builder.Services.AddControllers();

#endregion

#region Permission Configration

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionOrRolesHandler>();

//builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
//builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

//builder.Services.Configure<SecurityStampValidatorOptions>(options =>
//{
//    options.ValidationInterval = TimeSpan.Zero;
//});

#endregion

#region Authentication Configration

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidIssuer = builder.Configuration["JWT:Issuer"],
        ValidAudience = builder.Configuration["JWT:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:Key"])),
        ClockSkew = TimeSpan.Zero
    };
});

#endregion

#region Cors Configration

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowOrigins",
        builder =>
        {
            builder.WithOrigins("http://localhost:4200", 
                "https://shippnigmanagementsystem.vercel.app",
                "https://shipping-management-system.vercel.app",
                "https://api-documentation-iota.vercel.app")
                   .AllowAnyMethod()
                   .AllowAnyHeader()
                   .AllowCredentials();
            });
});

#endregion

#region Database Configuration

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseLazyLoadingProxies().UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

#endregion

#region Identity Configration

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
    options.User.RequireUniqueEmail = true;
}).AddEntityFrameworkStores<ApplicationDbContext>()
 .AddTokenProvider<DataProtectorTokenProvider<ApplicationUser>>(TokenOptions.DefaultProvider);

#endregion

#region Get Section Configration

#region JWT Configration

builder.Services.Configure<JWT>(builder.Configuration.GetSection(nameof(JWT)));

#endregion

#region Admin Configration

builder.Services.Configure<AdminLogin>(builder.Configuration.GetSection(nameof(AdminLogin)));

#endregion

#region Email Configration

builder.Services.Configure<EmailConfiguration>(builder.Configuration.GetSection(nameof(EmailConfiguration)));

#endregion

#endregion

#region Dependancy Injection Configration

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

#endregion

#region OpenAPI Configration
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

#endregion

#region Exption Handling

//builder.Services.Configure<ApiBehaviorOptions>(Options =>
//{
//    Options.InvalidModelStateResponseFactory = (ActionContext) =>
//    {
//        var errors = ActionContext.ModelState.Where(p => p.Value.Errors.Count() > 0).SelectMany(p => p.Value.Errors).Select(e => e.ErrorMessage).ToArray();
//        var reponse = new APIResponseValidationError(errors);
//        return new BadRequestObjectResult(reponse);
//    };
//});

#endregion

#region Swagger Configration

builder.Services.AddSwaggerGen(option =>
{
    option.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "ShipFlow Shipping Management API",
        Description = "ShipFlow is the backend API of a shipping management system, built with ASP.NET Core. Merchants create shipping orders, shipping representatives deliver them, and admins and employees manage the company's data.\n" +
          "\n" +
          "## What the API covers\n" +
          "\n" +
          "- **Orders**: create orders, work out the shipping fee, assign an order to a representative and move it through its states (`New`, `Pendding`, `DeliveredToTheRepresentative`, `Delivered` and so on).\n" +
          "- **People**: merchants, shipping representatives and employees.\n" +
          "- **Setup data**: governorates, cities, branches, charge types (delivery speed levels), rejection reasons and the global pricing settings.\n" +
          "- **Access control**: employee permission groups.\n" +
          "- **Dashboard**: order and revenue statistics.\n" +
          "\n" +
          "## Authentication\n" +
          "\n" +
          "Call `POST /Account/Login` to get a JWT. Send it in the `Authorization` header as `Bearer {token}`. Tokens last 30 days.\n" +
          "\n" +
          "Most endpoints need a token. These do not: the three login and password-reset endpoints, `GET /Dashboard`, and all `RejectedReasons` endpoints.\n" +
          "\n" +
          "There are four roles: Admin, Merchant, Shipping Representative and Employee. Employees also need a specific permission for each action, for example `Orders.Edit`. Each operation below lists who can call it.\n" +
          "\n" +
          "## Things to know\n" +
          "\n" +
          "- Deleting is a soft delete in most places. The `Delete` endpoints flip an `IsDeleted` flag, so calling one twice restores the record. The exceptions are `RejectedReasons` and `Group`, which delete for real.\n" +
          "- List endpoints are paginated with `PageIndex` and `PageSize`. The maximum page size differs per endpoint and is listed on each one.\n" +
          "- Many errors come back as a plain text message, not JSON.\n" +
          "- The order state is spelled `Pendding` in the API. Use that spelling in requests.",
        Contact = new OpenApiContact
        {
            Name = "Khaled Ayman",
            Email = "khaled654ayman0@gmail.com",
            Url = new Uri("https://github.com/khaledaymn")
        }
    });

    // JWT Authentication setup
    option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\"",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        BearerFormat = "JWT",
        Scheme = "Bearer"
    });

    option.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Name = "Bearer",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });

    option.ExampleFilters();
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        option.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
    option.TagActionsBy(api =>
    {
        var tag = api.ActionDescriptor.EndpointMetadata
                     .OfType<SwaggerOperationAttribute>()
                     .FirstOrDefault()?.Tags;

        if (tag != null && tag.Length > 0)
        {
            return tag;
        }

        return new[] { api.ActionDescriptor.RouteValues["controller"] };
    });
    option.CustomSchemaIds(type => type.FullName?.Replace("ECommerce.", ""));
    option.EnableAnnotations();
    option.DocumentFilter<TagDescriptionsDocumentFilter>();
});
builder.Services.AddSwaggerExamplesFromAssemblyOf<Program>();

#endregion

#endregion

#region Build Application

var app = builder.Build();

#endregion

#region Check Environment

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
}
app.MapOpenApi();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    var prefix = string.IsNullOrEmpty(options.RoutePrefix) ? "." : "..";
    options.SwaggerEndpoint($"{prefix}/swagger/v1/swagger.json", "Shiping Management System v1");
    options.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
    options.DisplayRequestDuration();
});

#endregion

#region Middleware

//app.UseMiddleware<ConvensionExceptionMiddleWare>();

app.UseHttpsRedirection();

app.UseCors("AllowOrigins");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

#endregion
