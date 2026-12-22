import { Injectable, computed, inject } from '@angular/core';
import { forkJoin } from 'rxjs';
import { Api } from './api';
import { live } from './live';
import { Session } from './session';

@Injectable({ providedIn: 'root' })
export class Directory {
  private readonly api = inject(Api);
  private readonly session = inject(Session);
  private readonly data = live(
    () => (this.session.signedIn() ? this.session.token() : undefined),
    () => forkJoin({ stations: this.api.stations(), hospitals: this.api.hospitals() }),
  );

  readonly stations = computed(() => this.data.value()?.stations ?? []);
  readonly hospitals = computed(() => this.data.value()?.hospitals ?? []);
  readonly ownHospitals = computed(() =>
    this.hospitals().filter((h) => h.bloodEstablishmentId === this.session.stationId()),
  );
  readonly workplace = computed(() =>
    this.session.isLab()
      ? this.stationName(this.session.stationId())
      : (this.hospitals().find((h) => h.id === this.session.hospitalId())?.name ?? ''),
  );

  stationName(id: number | null): string {
    return this.stations().find((station) => station.id === id)?.name ?? '';
  }

  hospitalName(id: number): string {
    return this.hospitals().find((hospital) => hospital.id === id)?.name ?? '';
  }
}
