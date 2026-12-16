namespace HemaFlow.Domain;

public static class RuleCodes
{
    public const string P1IncompatibleBloodGroup = "P1_INCOMPATIBLE_BLOOD_GROUP";
    public const string P1WrongComponentType = "P1_WRONG_COMPONENT_TYPE";
    public const string P1UnitExpired = "P1_UNIT_EXPIRED";
    public const string P1IncompleteAllocation = "P1_INCOMPLETE_ALLOCATION";
    public const string P1RequestAlreadyAllocated = "P1_REQUEST_ALREADY_ALLOCATED";
    public const string P1UnitAtOtherEstablishment = "P1_UNIT_AT_OTHER_ESTABLISHMENT";
    public const string P2DonorAge = "P2_DONOR_AGE";
    public const string P2DonationInterval = "P2_DONATION_INTERVAL";
    public const string P2FutureDonationDate = "P2_FUTURE_DONATION_DATE";
    public const string P3InvalidStatusTransition = "P3_INVALID_STATUS_TRANSITION";
    public const string P4UnknownPatientBloodGroup = "P4_UNKNOWN_PATIENT_BLOOD_GROUP";
    public const string DonorLockedAfterDonation = "DONOR_LOCKED_AFTER_DONATION";
}