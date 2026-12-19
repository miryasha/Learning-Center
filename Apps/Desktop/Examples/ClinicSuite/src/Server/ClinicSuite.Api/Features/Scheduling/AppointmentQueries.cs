using System.Linq.Expressions;
using ClinicSuite.Contracts.Scheduling;
using ClinicSuite.Data;
using ClinicSuite.Domain.Scheduling;
using Microsoft.EntityFrameworkCore;
using ContractStatus = ClinicSuite.Contracts.Scheduling.AppointmentStatus;
using DomainStatus = ClinicSuite.Domain.Scheduling.AppointmentStatus;

namespace ClinicSuite.Api.Features.Scheduling;

public static class AppointmentQueries
{
    /// <summary>
    /// Appointments with the patient's, doctor's and room's names, in one SQL query with joins. Loading each appointment
    /// and then its patient one by one would send one query per row (the "N+1" problem, module 11).
    /// </summary>
    public static IQueryable<AppointmentDto> AppointmentRows(this ClinicDbContext db, Expression<Func<Appointment, bool>> filter)
    {
        ArgumentNullException.ThrowIfNull(db);
        return from a in db.Appointments.AsNoTracking().Where(filter)
               join p in db.Patients on a.PatientId equals p.Id
               join d in db.Doctors on a.DoctorId equals d.Id
               join r in db.Rooms on a.RoomId equals r.Id
               orderby a.StartUtc, d.Name
               select new AppointmentDto(
                   a.Id, a.PatientId, p.FirstName + " " + p.LastName, a.DoctorId, d.Name, a.RoomId, r.Name,
                   a.StartUtc, a.EndUtc, a.Reason, ToContract(a.Status));
    }

    public static ContractStatus ToContract(DomainStatus status) => status switch
    {
        DomainStatus.Booked => ContractStatus.Booked,
        DomainStatus.Completed => ContractStatus.Completed,
        DomainStatus.Cancelled => ContractStatus.Cancelled,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };
}
