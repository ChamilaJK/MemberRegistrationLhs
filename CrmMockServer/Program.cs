var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var payload = new
{
    firstName = "Alex",
    lastName = "Nguyen",
    dateOfBirth = "1990-04-12",
    email = "alex.nguyen@example.com",
    membershipType = "Single",
    registeredAt = "2026-06-01T09:00:00Z"
};

app.MapGet("/api/mock/crm-registrations", (int? statusCode) =>
{
    var responseStatusCode = statusCode ?? StatusCodes.Status200OK;

    if (responseStatusCode is < 200 or > 599)
    {
        return Results.BadRequest(new
        {
            error = "statusCode must be between 200 and 599."
        });
    }

    return Results.Json(payload, statusCode: responseStatusCode);
});

app.Run("http://localhost:5055");
