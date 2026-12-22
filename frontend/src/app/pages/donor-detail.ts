import { Component, computed, inject, input, numberAttribute } from '@angular/core';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';
import { Api } from '../core/api';
import { Directory } from '../core/directory';
import { ageOn, today } from '../core/format';
import { live } from '../core/live';
import { Donation, Donor } from '../core/models';
import { PIPES } from '../core/pipes';
import { Refresh } from '../core/refresh';
import { Session } from '../core/session';
import { fill, texts } from '../core/texts';
import { DonationForm } from '../forms/donation-form';
import { DonorForm } from '../forms/donor-form';
import { TestResultForm } from '../forms/test-result-form';
import { BloodDrop } from '../shared/blood-drop';
import { Dialogs } from '../shared/dialogs';
import { History, historyOf } from '../shared/history';
import { Icon } from '../shared/icon';
import { PageHeader } from '../shared/page-header';
import { SkeletonRows, State } from '../shared/state';
import {
  ComponentLabel,
  DonationStatusTag,
  EligibilityTag,
  Expiry,
  UnitStatusTag,
} from '../shared/tags';
import { Toast } from '../shared/toast';
import { Write } from '../shared/write';

@Component({
  imports: [
    ...PIPES,
    BloodDrop,
    ComponentLabel,
    DonationStatusTag,
    EligibilityTag,
    Expiry,
    History,
    Icon,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    PageHeader,
    RouterLink,
    SkeletonRows,
    State,
    UnitStatusTag,
    Write,
  ],
  templateUrl: './donor-detail.html',
  styleUrl: './donor-detail.scss',
  host: { class: 'page' },
})
export class DonorDetail {
  protected readonly t = texts;
  protected readonly directory = inject(Directory);
  private readonly session = inject(Session);
  private readonly api = inject(Api);
  private readonly dialogs = inject(Dialogs);
  private readonly refresh = inject(Refresh);
  private readonly router = inject(Router);
  private readonly toast = inject(Toast);
  readonly id = input.required({ transform: numberAttribute });
  protected readonly donor = live(
    () => this.id(),
    (id) => this.api.donor(id),
  );
  protected readonly donations = live(
    () => this.id(),
    (id) => this.api.donations(id),
    { rows: (donations) => donations },
  );
  protected readonly history = historyOf('donors', this.id);
  protected readonly title = computed(() => {
    const donor = this.donor.value();
    return donor ? this.nameOf(donor) : texts.units.donor;
  });
  protected readonly age = computed(() => {
    const donor = this.donor.value();
    return donor ? ageOn(donor.dateOfBirth, today()) : 0;
  });

  protected isOwn(record: { bloodEstablishmentId: number }): boolean {
    return record.bloodEstablishmentId === this.session.stationId();
  }

  protected edit(donor: Donor): void {
    this.dialogs.open<Donor>(DonorForm, donor).subscribe((saved) => {
      if (!saved) return;
      this.refresh.now();
      this.toast.ok(texts.donor.updated);
    });
  }

  protected remove(donor: Donor): void {
    const name = this.nameOf(donor);
    this.dialogs
      .confirm({
        title: fill(texts.donor.deleteTitle, { name }),
        text: texts.donor.deleteText,
        confirm: texts.donor.deleteConfirm,
        danger: true,
        run: () => this.api.deleteDonor(donor.id),
      })
      .subscribe((outcome) => {
        if (outcome.failure) {
          this.refresh.now();
          this.toast.error(outcome.failure.text);
          return;
        }
        this.toast.ok(fill(texts.donor.deleted, { name }));
        void this.router.navigate(['/donors']);
      });
  }

  protected record(donor: Donor, donation: Donation | null): void {
    this.dialogs.open<Donation>(DonationForm, { donor, donation }).subscribe((saved) => {
      if (!saved) return;
      this.refresh.now();
      if (donation) this.toast.ok(texts.donation.updated);
      else
        this.toast.ok(texts.donation.created, texts.donor.testResult, () =>
          this.test(donor, saved),
        );
    });
  }

  protected test(donor: Donor, donation: Donation): void {
    this.dialogs.open<Donation>(TestResultForm, { donor, donation }).subscribe((saved) => {
      if (!saved) return;
      this.refresh.now();
      this.toast.ok(
        saved.status === 'Released' ? texts.donation.released : texts.donation.discarded,
      );
    });
  }

  private nameOf(donor: Donor): string {
    return `${donor.firstName} ${donor.lastName}`;
  }
}
