export type Role = 'LabTechnician' | 'Hospital';
export type ComponentType = 'RedCells' | 'Plasma';
export type DonationStatus = 'Collected' | 'Released' | 'Discarded';
export type UnitStatus = 'Quarantined' | 'Available' | 'Allocated' | 'Issued' | 'Discarded';
export type RequestStatus = 'New' | 'OnHold' | 'Allocated' | 'Issued' | 'Cancelled';
export type Priority = 'Routine' | 'Urgent' | 'Emergency';
export type Eligibility = 'Eligible' | 'IntervalDeferral' | 'AgeDeferral';
export type AvailabilityLevel = 'None' | 'Low' | 'Enough';
export type ChangeAction = 'Created' | 'Updated' | 'Deleted';

export const BLOOD_GROUPS = ['O-', 'O+', 'A-', 'A+', 'B-', 'B+', 'AB-', 'AB+'] as const;
export const COMPONENTS: readonly ComponentType[] = ['RedCells', 'Plasma'];
export const REQUEST_STATUSES: readonly RequestStatus[] = [
  'New',
  'OnHold',
  'Allocated',
  'Issued',
  'Cancelled',
];
export const UNIT_STATUSES: readonly UnitStatus[] = [
  'Quarantined',
  'Available',
  'Allocated',
  'Issued',
  'Discarded',
];
export const PRIORITIES: readonly Priority[] = ['Routine', 'Urgent', 'Emergency'];

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface StockAvailability {
  componentType: ComponentType;
  bloodGroup: string;
  level: AvailabilityLevel;
}

export interface LoginResult {
  accessToken: string;
  expiresAt: string;
  role: Role;
  bloodEstablishmentId: number | null;
  hospitalId: number | null;
}

export interface Station {
  id: number;
  name: string;
  city: string;
  code: string;
}

export interface Hospital extends Station {
  bloodEstablishmentId: number;
}

export interface Donor {
  id: number;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  bloodGroup: string;
  email: string | null;
  bloodEstablishmentId: number;
  donationCount: number;
  lastDonationDate: string | null;
  eligibility: Eligibility;
  nextEligibleDate: string | null;
  version: number;
}

export interface BloodUnit {
  id: number;
  donationId: number;
  bloodEstablishmentId: number;
  componentType: ComponentType;
  bloodGroup: string;
  volumeMl: number;
  expiryDate: string;
  isExpired: boolean;
  status: UnitStatus;
  bloodRequestId: number | null;
  discardReason: string | null;
}

export interface Donation {
  id: number;
  donorId: number;
  bloodEstablishmentId: number;
  date: string;
  volumeMl: number;
  status: DonationStatus;
  testedAt: string | null;
  testNote: string | null;
  units: BloodUnit[];
  version: number;
}

export interface BloodRequest {
  id: number;
  hospitalId: number;
  hospitalName: string;
  bloodEstablishmentId: number;
  componentType: ComponentType;
  patientBloodGroup: string | null;
  quantity: number;
  priority: Priority;
  note: string | null;
  status: RequestStatus;
  holdReason: 'Shortage' | null;
  createdAt: string;
  issuedAt: string | null;
  allocatedUnitIds: number[];
  version: number;
}

export interface FieldChange {
  field: string;
  oldValue: string | null;
  newValue: string | null;
}

export interface ChangeEntry {
  id: number;
  action: ChangeAction;
  changedAt: string;
  changedByUserId: number;
  changedByEmail: string;
  changes: FieldChange[];
}

export interface MonthlyUsage {
  hospitalId: number;
  hospitalName: string;
  year: number;
  month: number;
  unitCount: number;
  volumeMl: number;
}

export interface ImportSummary {
  processed: number;
  imported: number;
  rejected: number;
  errors: { line: number; reason: string }[];
}

export interface DonorInput {
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  bloodGroup: string;
  email: string | null;
}

export interface DonationInput {
  date: string;
  volumeMl: number;
}

export interface RequestInput {
  componentType: ComponentType;
  patientBloodGroup: string | null;
  quantity: number;
  priority: Priority;
  note: string | null;
}

export type Entity = 'donors' | 'donations' | 'blood-units' | 'blood-requests';
export type Query = Record<string, string | number | boolean | null | undefined>;
