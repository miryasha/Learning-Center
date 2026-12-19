using System.Net;
using ClinicSuite.ApiClient;
using ClinicSuite.Contracts.Patients;

namespace ClinicSuite.Modules.Patients.Tests.Fakes;

/// <summary>
/// The Patients server, as a list in memory. It keeps the rules the ViewModels react to: a duplicate is refused with
/// 409, and so is a contact change sent with an old version. <see cref="FailWith"/> makes every call fail.
/// </summary>
public sealed class FakePatientsApi : IPatientsApi
{
    private readonly List<PatientDto> _patients = [];
    private int _nextId = 1;

    public ApiException? FailWith { get; set; }

    public List<CreatePatientRequest> Created { get; } = [];

    public List<UpdatePatientContactRequest> ContactChanges { get; } = [];

    public PatientDto Add(string first, string last, string phone = "555-0100", DateOnly? born = null)
    {
        var patient = new PatientDto(_nextId++, first, last, born ?? new DateOnly(1990, 4, 12), phone, "v1");
        _patients.Add(patient);
        return patient;
    }

    /// <summary>Someone else saves the patient: the stored version changes, so a save with the old one is refused.</summary>
    public void ChangedByAnotherUser(int id)
    {
        var index = _patients.FindIndex(p => p.Id == id);
        _patients[index] = _patients[index] with { Version = _patients[index].Version + "x" };
    }

    public Task<PatientDto?> GetAsync(int id, CancellationToken ct = default)
    {
        ThrowIfFailing();
        return Task.FromResult(_patients.SingleOrDefault(p => p.Id == id));
    }

    public Task<IReadOnlyList<PatientDto>> SearchAsync(string query, CancellationToken ct = default)
    {
        ThrowIfFailing();
        IReadOnlyList<PatientDto> found = _patients
            .Where(p => p.FullName.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return Task.FromResult(found);
    }

    public Task<PatientDto> CreateAsync(CreatePatientRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ThrowIfFailing();
        if (_patients.Any(p => p.FirstName == request.FirstName && p.LastName == request.LastName && p.DateOfBirth == request.DateOfBirth))
        {
            throw new ApiException($"{request.FirstName} {request.LastName}, born {request.DateOfBirth:yyyy-MM-dd}, is already registered. Search for them instead.",
                                   HttpStatusCode.Conflict);
        }
        Created.Add(request);
        return Task.FromResult(Add(request.FirstName, request.LastName, request.Phone, request.DateOfBirth));
    }

    public Task<PatientDto> UpdateContactAsync(int id, UpdatePatientContactRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ThrowIfFailing();
        var index = _patients.FindIndex(p => p.Id == id);
        if (_patients[index].Version != request.Version)
        {
            throw new ApiException("Someone else changed this patient after you opened it. Reload the patient, then make your change again.",
                                   HttpStatusCode.Conflict);
        }
        ContactChanges.Add(request);
        _patients[index] = _patients[index] with { Phone = request.Phone, Version = request.Version + "+" };
        return Task.FromResult(_patients[index]);
    }

    private void ThrowIfFailing()
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }
    }
}
