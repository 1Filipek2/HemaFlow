namespace HemaFlow.Domain;

public enum ComponentType { RedCells, Plasma }

public enum DonationStatus { Collected, Released, Discarded }

public enum BloodUnitStatus { Quarantined, Available, Allocated, Issued, Discarded }

public enum BloodRequestStatus { New, OnHold, Allocated, Issued, Cancelled }

public enum Priority { Routine, Urgent, Emergency }

public enum HoldReason { Shortage }

public enum StockLevel { None, Low, Enough }

public enum UserRole { LabTechnician, Hospital }

public enum ChangeAction { Created, Updated, Deleted }