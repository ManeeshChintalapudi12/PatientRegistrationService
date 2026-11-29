using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using PatientRegistrationService.Data;
using Xunit;

namespace PatientRegistrationService.Tests;

/// <summary>
/// End-to-end tests for the Patient API. The app is hosted in-memory and
/// the SQL Server DbContext is swapped for EF Core's in-memory provider,
/// so no database or connection string is needed to run these tests.
/// </summary>
public class PatientApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public PatientApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Drop the SQL Server configuration entirely: AddDbContext
                // registers the provider both as DbContextOptions<T> and as
                // an IDbContextOptionsConfiguration<T>, so removing only the
                // options leaves SQL Server registered alongside InMemory
                // and EF Core refuses to run with two providers.
                foreach (var descriptor in services
                    .Where(d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>)
                        || d.ServiceType == typeof(IDbContextOptionsConfiguration<ApplicationDbContext>))
                    .ToList())
                {
                    services.Remove(descriptor);
                }

                // The name must be fixed here, not generated inside the
                // options lambda: the lambda runs every time options are
                // resolved (once per request scope), so a Guid inside it
                // would give each request its own empty database.
                var dbName = $"PatientApiTests-{Guid.NewGuid()}";
                services.AddDbContext<ApplicationDbContext>(options =>
                    options.UseInMemoryDatabase(dbName));
            });
        }).CreateClient();
    }

    private static object ValidPatientPayload() => new
    {
        firstName = "Asha",
        lastName = "Rao",
        dateOfBirth = "1990-05-14T00:00:00",
        insurance = "Aetna",
        phone = 2145550148L,
        streetAddress = "123 Main St",
        city = "Frisco",
        state = "TX",
        zipCode = "75034",
        country = "USA",
        selectGender = "Female",
        medicalHistory = new[] { "Asthma" },
        maritalStatus = "Single"
    };

    [Fact]
    public async Task Register_ValidPatient_ReturnsOkAndPersists()
    {
        var response = await _client.PostAsJsonAsync("/api/Patient/Register", ValidPatientPayload());

        Assert.True(response.IsSuccessStatusCode,
            $"Register failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Patient saved successfully", body);

        // The saved patient is retrievable by the id the API returned.
        using var doc = JsonDocument.Parse(body);
        var id = doc.RootElement.GetProperty("patient").GetProperty("id").GetInt32();

        var get = await _client.GetAsync($"/api/Patient/GetPatientInformation/{id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var fetched = await get.Content.ReadAsStringAsync();
        Assert.Contains("Asha", fetched);
        Assert.Contains("Rao", fetched);
    }

    [Fact]
    public async Task Register_MissingFirstName_ReturnsBadRequest()
    {
        var invalid = new
        {
            lastName = "Rao",
            dateOfBirth = "1990-05-14T00:00:00",
            phone = 2145550148L
        };

        var response = await _client.PostAsJsonAsync("/api/Patient/Register", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_MissingLastName_ReturnsBadRequest()
    {
        var invalid = new
        {
            firstName = "Asha",
            dateOfBirth = "1990-05-14T00:00:00",
            phone = 2145550148L
        };

        var response = await _client.PostAsJsonAsync("/api/Patient/Register", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_FutureDateOfBirth_ReturnsBadRequest()
    {
        var invalid = new
        {
            firstName = "Asha",
            lastName = "Rao",
            dateOfBirth = DateTime.Today.AddDays(1).ToString("yyyy-MM-ddTHH:mm:ss"),
            phone = 2145550148L
        };

        var response = await _client.PostAsJsonAsync("/api/Patient/Register", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_MissingDateOfBirth_ReturnsBadRequest()
    {
        var invalid = new
        {
            firstName = "Asha",
            lastName = "Rao",
            phone = 2145550148L
        };

        var response = await _client.PostAsJsonAsync("/api/Patient/Register", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetPatientInformation_UnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/Patient/GetPatientInformation/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
