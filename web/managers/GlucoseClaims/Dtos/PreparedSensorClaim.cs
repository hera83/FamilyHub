using web.Repositories.GlucoseClaims.Dtos;

namespace web.Managers.GlucoseClaims.Dtos;

/// <summary>
/// A new claim over the sensor in use now, ready for "Reklamér": the change it was put in with (null when it is not known) and what
/// is known already – what the box said, the day it was put in and today as the day it failed.
/// </summary>
public sealed record PreparedSensorClaim(Guid? ChangeId, GlucoseClaimDetailsDto Details);
