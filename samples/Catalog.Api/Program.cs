using Microservice.Platform.Hosting.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Bootstrap chassis
builder.AddMicroserviceChassis(chassis =>
{
    chassis.AddMessaging();
});

var app = builder.Build();

// Enable middleware pipeline (Correlation, ExceptionHandler, OpenAPI/Scalar, Health)
app.UseMicroserviceChassis();

var catalog = app.MapGroup("/api/v1/catalog").WithTags("Catalog");

catalog.MapGet("/items", () => Results.Ok(new[]
{
    new { Id = Guid.NewGuid(), Name = "Pro Laptop", Price = 1299.99m, InStock = true },
    new { Id = Guid.NewGuid(), Name = "Wireless Mouse", Price = 49.99m, InStock = true },
    new { Id = Guid.NewGuid(), Name = "Mechanical Keyboard", Price = 119.99m, InStock = true }
}))
.WithName("GetCatalogItems")
.Produces(StatusCodes.Status200OK);

catalog.MapGet("/items/{id:guid}", (Guid id) => Results.Ok(
    new { Id = id, Name = "Pro Laptop", Price = 1299.99m, InStock = true }
))
.WithName("GetCatalogItemById")
.Produces(StatusCodes.Status200OK);

app.Run();
