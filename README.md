# ShipSmart: Shipping Management System (API)

ASP.NET Core Web API behind **ShipSmart**, a shipping and delivery management platform for merchants, employees, admins and delivery reps. The Angular client lives in [shipping-management-system-web](https://github.com/khaledaymanmahmoud/shipping-management-system-web).

**Live demo (web app):** https://shipping-management-system.vercel.app/

![Dashboard](https://github.com/khaledaymanmahmoud/shipping-management-system-web/blob/master/docs/screenshots/dashboard.png)

More screenshots are in the web repo: [docs/screenshots](https://github.com/khaledaymanmahmoud/shipping-management-system-web/tree/master/docs/screenshots).

## Features

- Order workflow across states such as New, Pending, Delivered to the Representative, Delivered, Partially Delivered, Postponed, Cannot Be Reached, Canceled by Customer and Rejected.
- Pricing based on standard weights, city charges and special rates per merchant.
- Dashboards and statistics for orders, revenue and delivery performance.
- Permission-based access control: admins define module-level permissions per employee group.
- ASP.NET Core Identity with JWT bearer authentication, lockout rules and password reset by email.
- Branches, cities and governorates, shipping types, rejected-reasons library.
- Soft delete for users and records.
- Swagger UI for exploring the API.

## Roles

| Role | Purpose |
| --- | --- |
| Admin | Full control, settings, permission groups |
| Employee | Day-to-day order and user management, limited by permission group |
| Merchant | Creates and follows their own orders |
| Delivery rep | Handles assigned deliveries and updates status |

## Tech stack

- .NET 9, ASP.NET Core Web API
- Entity Framework Core 9 (SQL Server, lazy-loading proxies)
- ASP.NET Core Identity and JWT bearer authentication
- Swagger (Swashbuckle) with request examples and annotations
- MailKit for sending email
- Patterns: Unit of Work, Specification pattern, permission policy handlers

## Architecture

Layered (clean architecture style), four projects:

```
ShippingManagementSystem.sln
  ShippingManagementSystem.Web             # controllers, Program.cs, Swagger setup
  ShippingManagementSystem.Application     # services, filters, settings, Unit of Work
  ShippingManagementSystem.Domain          # entities, user types, interfaces
  ShippingManagementSystem.Infrastructure  # DbContext, data access, email
```

Web depends on Application and Infrastructure. Application depends on Domain and Infrastructure. Infrastructure depends on Domain. Authorization uses custom policy providers and handlers so endpoints can require a permission, or a permission or a role.

## API Documentation

Full interactive API reference (ReDoc) for the Shipping Management System: [View the API docs](https://api-documentation-iota.vercel.app/?spec=specs/ShippingManagementSystem.json&n1=Shipping&n2=Management).

## Run locally

You need the .NET 9 SDK and a SQL Server instance (LocalDB works).

```bash
git clone https://github.com/khaledaymanmahmoud/shipping-management-system-api.git
cd shipping-management-system-api
```

Set configuration with user secrets so no secret lands in git. Run these from the `ShippingManagementSystem.Web` folder:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your SQL Server connection string>"
dotnet user-secrets set "JWT:Key" "<a long random string, 32+ characters>"
dotnet user-secrets set "JWT:Issuer" "<issuer>"
dotnet user-secrets set "JWT:Audience" "<audience>"
dotnet user-secrets set "AdminLogin:Email" "<admin email>"
dotnet user-secrets set "AdminLogin:Password" "<admin password>"
dotnet user-secrets set "EmailConfiguration:From" "<sender address>"
dotnet user-secrets set "EmailConfiguration:SmtpServer" "<smtp host>"
dotnet user-secrets set "EmailConfiguration:Port" "465"
dotnet user-secrets set "EmailConfiguration:Username" "<smtp user>"
dotnet user-secrets set "EmailConfiguration:Password" "<smtp password or app password>"
dotnet user-secrets set "EmailConfiguration:PasswordResetLink" "<web app reset-password URL>"
```

Then create the database and run:

```bash
dotnet ef database update --project ../ShippingManagementSystem.Infrastructure --startup-project .
dotnet run
```

Open `/swagger` on the address the console prints. To use the web client, run [shipping-management-system-web](https://github.com/khaledaymanmahmoud/shipping-management-system-web) on `http://localhost:4200`, which the API allows through CORS.

Never commit real connection strings, JWT keys, SMTP passwords or admin credentials.

## Demo accounts

The live demo uses fictional seed data. Every seeded user has an `@example.com` email and the password `Demo@12345`, for example `saramahmoud@example.com` (employee) and `noor.fashion@example.com` (merchant). Please don't change or delete data on the shared demo.

## Related

- Web client: https://github.com/khaledaymanmahmoud/shipping-management-system-web

## License

MIT, see [LICENSE](LICENSE).
