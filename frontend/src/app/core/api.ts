import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { EMPTY, Observable, expand, map, reduce } from 'rxjs';
import { LOGIN_URL } from './interceptor';
import {
  BloodRequest,
  BloodUnit,
  ChangeEntry,
  Donation,
  DonationInput,
  Donor,
  DonorInput,
  Entity,
  Hospital,
  ImportSummary,
  LoginResult,
  MonthlyUsage,
  Paged,
  Query,
  RequestInput,
  Station,
  StockAvailability,
} from './models';

const MAX_PAGE_SIZE = 100;

function withQuery(url: string, query: Query): string {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(query)) {
    if (value !== null && value !== undefined && value !== '') params.set(name, String(value));
  }
  const text = params.toString();
  return text ? `${url}?${text}` : url;
}

function ifMatch(version: number): { headers: Record<string, string> } {
  return { headers: { 'If-Match': `"${version}"` } };
}

@Injectable({ providedIn: 'root' })
export class Api {
  private readonly http = inject(HttpClient);

  login(email: string, password: string): Observable<LoginResult> {
    return this.http.post<LoginResult>(LOGIN_URL, { email, password });
  }

  stations(): Observable<Station[]> {
    return this.http.get<Station[]>('/api/blood-establishments');
  }

  hospitals(): Observable<Hospital[]> {
    return this.http.get<Hospital[]>('/api/hospitals');
  }

  availability(): Observable<StockAvailability[]> {
    return this.http.get<StockAvailability[]>('/api/stock-availability');
  }

  donors(query: Query): Observable<Paged<Donor>> {
    return this.http.get<Paged<Donor>>(withQuery('/api/donors', query));
  }

  donor(id: number): Observable<Donor> {
    return this.http.get<Donor>(`/api/donors/${id}`);
  }

  createDonor(input: DonorInput): Observable<Donor> {
    return this.http.post<Donor>('/api/donors', input);
  }

  updateDonor(id: number, version: number, input: DonorInput): Observable<Donor> {
    return this.http.put<Donor>(`/api/donors/${id}`, input, ifMatch(version));
  }

  deleteDonor(id: number): Observable<void> {
    return this.http.delete<void>(`/api/donors/${id}`);
  }

  importDonors(file: File): Observable<ImportSummary> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<ImportSummary>('/api/donors/import', form);
  }

  donations(donorId: number): Observable<Donation[]> {
    return this.http.get<Donation[]>(`/api/donors/${donorId}/donations`);
  }

  donation(id: number): Observable<Donation> {
    return this.http.get<Donation>(`/api/donations/${id}`);
  }

  recordDonation(donorId: number, input: DonationInput): Observable<Donation> {
    return this.http.post<Donation>(`/api/donors/${donorId}/donations`, input);
  }

  updateDonation(id: number, version: number, input: DonationInput): Observable<Donation> {
    return this.http.put<Donation>(`/api/donations/${id}`, input, ifMatch(version));
  }

  recordTestResult(id: number, passed: boolean, note: string | null): Observable<Donation> {
    return this.http.post<Donation>(`/api/donations/${id}/test-result`, { passed, note });
  }

  units(query: Query): Observable<Paged<BloodUnit>> {
    return this.http.get<Paged<BloodUnit>>(withQuery('/api/blood-units', query));
  }

  allUnits(query: Query): Observable<BloodUnit[]> {
    const load = (page: number) => this.units({ ...query, page, pageSize: MAX_PAGE_SIZE });
    return load(1).pipe(
      expand((result) => (result.page < result.totalPages ? load(result.page + 1) : EMPTY)),
      map((result) => result.items),
      reduce((all, items) => [...all, ...items], [] as BloodUnit[]),
    );
  }

  unit(id: number): Observable<BloodUnit> {
    return this.http.get<BloodUnit>(`/api/blood-units/${id}`);
  }

  discardUnit(id: number, reason: string): Observable<BloodUnit> {
    return this.http.post<BloodUnit>(`/api/blood-units/${id}/discard`, { reason });
  }

  requests(query: Query): Observable<Paged<BloodRequest>> {
    return this.http.get<Paged<BloodRequest>>(withQuery('/api/blood-requests', query));
  }

  request(id: number): Observable<BloodRequest> {
    return this.http.get<BloodRequest>(`/api/blood-requests/${id}`);
  }

  createRequest(input: RequestInput): Observable<BloodRequest> {
    return this.http.post<BloodRequest>('/api/blood-requests', input);
  }

  updateRequest(id: number, version: number, input: RequestInput): Observable<BloodRequest> {
    return this.http.put<BloodRequest>(`/api/blood-requests/${id}`, input, ifMatch(version));
  }

  allocate(id: number): Observable<BloodRequest> {
    return this.http.post<BloodRequest>(`/api/blood-requests/${id}/allocation`, null);
  }

  issue(id: number): Observable<BloodRequest> {
    return this.http.post<BloodRequest>(`/api/blood-requests/${id}/issue`, null);
  }

  cancelRequest(id: number): Observable<BloodRequest> {
    return this.http.post<BloodRequest>(`/api/blood-requests/${id}/cancellation`, null);
  }

  history(entity: Entity, id: number, pageSize: number): Observable<Paged<ChangeEntry>> {
    return this.http.get<Paged<ChangeEntry>>(
      withQuery(`/api/${entity}/${id}/history`, { pageSize }),
    );
  }

  usage(from: string, to: string): Observable<MonthlyUsage[]> {
    return this.http.get<MonthlyUsage[]>(withQuery('/api/reports/usage', { from, to }));
  }
}
