import { Component, inject } from '@angular/core';
import { Session } from '../core/session';
import { HospitalOverview } from './overview-hospital';
import { LabOverview } from './overview-lab';

@Component({
  imports: [HospitalOverview, LabOverview],
  template: `
    @if (session.isLab()) {
      <app-lab-overview />
    } @else {
      <app-hospital-overview />
    }
  `,
})
export class Overview {
  protected readonly session = inject(Session);
}
