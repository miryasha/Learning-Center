using System.Net;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;
using Microsoft.EntityFrameworkCore;

namespace ClinicSuite.Api.Tests;

[Collection(ApiTestGroup.Name)]
public class PatientsEndpointTests(ClinicApiFactory api)
{
    [Fact]
    public async Task A_registered_patient_can_be_read_back()
    {
        var patients = api.Patients();
        var created = await patients.CreateAsync(TestData.NewPatient());

        var read = await patients.GetAsync(created.Id);

        Assert.NotNull(read);
        Assert.Equal(created.LastName, read.LastName);
        Assert.NotEmpty(read.Version);
    }

    [Fact]
    public async Task Registering_the_same_person_twice_is_refused_with_a_message()
    {
        var patients = api.Patients();
        var request = TestData.NewPatient();
        await patients.CreateAsync(request);

        // Different case: SQL Server's collation ignores it, and so does the rule.
        var again = request with { FirstName = request.FirstName.ToUpperInvariant() };
        var ex = await Assert.ThrowsAsync<ApiException>(() => patients.CreateAsync(again));

        Assert.True(ex.IsRuleBroken);
        Assert.Contains("already registered", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_missing_name_is_refused_with_the_field_problem()
    {
        var ex = await Assert.ThrowsAsync<ApiException>(() => api.Patients().CreateAsync(TestData.NewPatient() with { FirstName = "" }));

        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
        Assert.Contains("FirstName", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Search_finds_patients_by_part_of_the_name_and_treats_percent_as_a_letter()
    {
        var patients = api.Patients();
        var created = await patients.CreateAsync(TestData.NewPatient());

        var found = await patients.SearchAsync(created.LastName[2..]);
        var wildcard = await patients.SearchAsync(created.LastName[..4] + "%" + created.LastName[5..]);

        Assert.Contains(found, p => p.Id == created.Id);
        Assert.DoesNotContain(wildcard, p => p.Id == created.Id);
    }

    [Fact]
    public async Task Saving_over_someone_elses_change_is_refused()
    {
        var patients = api.Patients();
        var loaded = await patients.CreateAsync(TestData.NewPatient());
        await patients.UpdateContactAsync(loaded.Id, new UpdatePatientContactRequest("555-0111", loaded.Version));   // a colleague saves first

        var ex = await Assert.ThrowsAsync<ApiException>(() =>
            patients.UpdateContactAsync(loaded.Id, new UpdatePatientContactRequest("555-0199", loaded.Version)));   // we still hold the old version

        Assert.True(ex.IsRuleBroken);
        Assert.Contains("Someone else changed this patient", ex.Message, StringComparison.Ordinal);
        Assert.Equal("555-0111", (await patients.GetAsync(loaded.Id))!.Phone);
    }

    [Fact]
    public async Task Each_registration_and_view_is_audited_with_the_user_name()
    {
        var created = await api.Patients(@"CONTOSO\ben").CreateAsync(TestData.NewPatient());
        await api.Patients(@"CONTOSO\ben").GetAsync(created.Id);

        await using var db = api.Database.NewContext();
        var actions = await db.AuditEntries.Where(a => a.PatientId == created.Id).OrderBy(a => a.Id).ToListAsync();

        Assert.Equal(["Registered patient", "Viewed patient"], actions.Select(a => a.Action));
        Assert.All(actions, a => Assert.Equal(@"CONTOSO\ben", a.UserName));
    }

    [Fact]
    public async Task A_caller_who_is_not_signed_in_gets_401()
    {
        var response = await api.CreateClient().GetAsync(new Uri("api/patients", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_signed_in_user_outside_the_staff_group_gets_403_and_a_plain_message()
    {
        var outsider = new PatientsApi(api.SignedIn(@"CONTOSO\visitor", group: @"CONTOSO\Guests"));

        var ex = await Assert.ThrowsAsync<ApiException>(() => outsider.SearchAsync(""));

        Assert.Equal(HttpStatusCode.Forbidden, ex.StatusCode);
        Assert.Contains("not allowed", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_health_check_needs_no_sign_in()
    {
        var response = await api.CreateClient().GetAsync(new Uri("health", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
