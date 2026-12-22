namespace HemaFlow.Domain;

public class BloodRequest : IVersioned
{
    private static readonly Dictionary<BloodRequestStatus, BloodRequestStatus[]> AllowedTransitions = new()
    {
        [BloodRequestStatus.New] = [BloodRequestStatus.Allocated, BloodRequestStatus.OnHold, BloodRequestStatus.Cancelled],
        [BloodRequestStatus.OnHold] =
            [BloodRequestStatus.Allocated, BloodRequestStatus.OnHold, BloodRequestStatus.Cancelled, BloodRequestStatus.New],
        [BloodRequestStatus.Allocated] = [BloodRequestStatus.Issued, BloodRequestStatus.Cancelled],
        [BloodRequestStatus.Issued] = [],
        [BloodRequestStatus.Cancelled] = [],
    };

    private readonly List<BloodUnit> _units = [];

    private BloodRequest() { }

    public int Id { get; private set; }
    public int HospitalId { get; private set; }
    public Hospital Hospital { get; private set; } = null!;
    public int BloodEstablishmentId { get; private set; }
    public BloodEstablishment BloodEstablishment { get; private set; } = null!;
    public ComponentType ComponentType { get; private set; }
    public AboGroup? PatientAboGroup { get; private set; }
    public bool? PatientIsRhDPositive { get; private set; }
    public int Quantity { get; private set; }
    public Priority Priority { get; private set; }
    public BloodRequestStatus Status { get; private set; }
    public HoldReason? HoldReason { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? IssuedAt { get; private set; }
    public DateOnly? IssueDate { get; private set; }
    public IReadOnlyCollection<BloodUnit> Units => _units;
    public uint Version { get; private set; }

    public BloodGroup? PatientBloodGroup =>
        PatientAboGroup.HasValue ? new BloodGroup(PatientAboGroup.Value, PatientIsRhDPositive ?? false) : null;

    public static BloodRequest Create(int hospitalId, int bloodEstablishmentId, ComponentType componentType,
        BloodGroup? patientBloodGroup, int quantity, Priority priority, string? note, DateTimeOffset now)
    {
        EnsurePositiveQuantity(quantity);
        EnsureGroupKnownUnlessEmergency(patientBloodGroup, priority);
        return new BloodRequest
        {
            HospitalId = hospitalId,
            BloodEstablishmentId = bloodEstablishmentId,
            ComponentType = componentType,
            PatientAboGroup = patientBloodGroup?.Abo,
            PatientIsRhDPositive = patientBloodGroup?.IsRhDPositive,
            Quantity = quantity,
            Priority = priority,
            Note = note,
            Status = BloodRequestStatus.New,
            CreatedAt = now,
        };
    }

    public void Update(ComponentType componentType, BloodGroup? patientBloodGroup, int quantity, Priority priority,
        string? note)
    {
        EnsurePositiveQuantity(quantity);
        EnsureGroupKnownUnlessEmergency(patientBloodGroup, priority);
        if (Status is BloodRequestStatus.Issued or BloodRequestStatus.Cancelled)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood request is closed",
                $"A blood request that is {Status} cannot be changed.");

        var changesAllocation = componentType != ComponentType || patientBloodGroup != PatientBloodGroup
                                || quantity != Quantity || priority != Priority;
        if (changesAllocation && _units.Count > 0)
            throw new RuleViolationException(RuleCodes.P1RequestAlreadyAllocated,
                "Blood request already has allocated units",
                "Component type, patient blood group, quantity and priority cannot change after allocation. Cancel the request and create a new one.");

        if (changesAllocation && Status == BloodRequestStatus.OnHold) TransitionTo(BloodRequestStatus.New);

        ComponentType = componentType;
        PatientAboGroup = patientBloodGroup?.Abo;
        PatientIsRhDPositive = patientBloodGroup?.IsRhDPositive;
        Quantity = quantity;
        Priority = priority;
        Note = note;
    }

    public bool CanTransitionTo(BloodRequestStatus next) => AllowedTransitions[Status].Contains(next);

    public void PutOnHold(HoldReason reason) => TransitionTo(BloodRequestStatus.OnHold, reason);

    public void CompleteAllocation() => TransitionTo(BloodRequestStatus.Allocated, check: () =>
    {
        if (_units.Count != Quantity)
            throw new RuleViolationException(RuleCodes.P1IncompleteAllocation, "Incomplete allocation",
                $"{_units.Count} of {Quantity} units allocated.");
    });

    public void Issue(DateTimeOffset now)
    {
        TransitionTo(BloodRequestStatus.Issued, check: () =>
        {
            foreach (var unit in _units) unit.EnsureCanIssue(now);
        });
        foreach (var unit in _units) unit.Issue();
        IssuedAt = now;
        IssueDate = SlovakTime.DateOf(now);
    }

    public IReadOnlyList<BloodUnit> Cancel(DateTimeOffset now)
    {
        TransitionTo(BloodRequestStatus.Cancelled, check: () =>
        {
            foreach (var unit in _units) unit.EnsureCanDeallocate();
        });
        var deallocated = _units.ToList();
        foreach (var unit in _units) unit.Deallocate(now);
        _units.Clear();
        return deallocated;
    }

    internal void EnsureAcceptsUnits()
    {
        if (Status is not (BloodRequestStatus.New or BloodRequestStatus.OnHold))
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood request accepts no units",
                $"The blood request is {Status}.");
        if (_units.Count >= Quantity)
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Blood request is already filled",
                $"The blood request asks for {Quantity} units.");
    }

    internal void AttachUnit(BloodUnit unit) => _units.Add(unit);

    private void TransitionTo(BloodRequestStatus next, HoldReason? reason = null, Action? check = null)
    {
        if (!CanTransitionTo(next))
            throw new RuleViolationException(RuleCodes.P3InvalidStatusTransition, "Status transition not allowed",
                $"The blood request cannot go from {Status} to {next}.");
        check?.Invoke();
        Status = next;
        HoldReason = next == BloodRequestStatus.OnHold ? reason : null;
    }

    private static void EnsurePositiveQuantity(int quantity)
    {
        if (quantity <= 0) throw new InvalidInputException("Quantity must be positive.");
    }

    private static void EnsureGroupKnownUnlessEmergency(BloodGroup? patientBloodGroup, Priority priority)
    {
        if (patientBloodGroup is null && priority != Priority.Emergency)
            throw new RuleViolationException(RuleCodes.P4UnknownPatientBloodGroup, "Unknown patient blood group",
                "An unknown patient blood group is allowed only for emergency priority.");
    }
}