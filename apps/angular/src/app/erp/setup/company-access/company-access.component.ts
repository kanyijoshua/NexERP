import { LocalizationService } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { IdentityRoleService } from '@abp/ng.identity/proxy';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  CompanyAccessCompanyDto,
  CompanyAccessDto,
  CompanyAccessPrincipalType,
  CompanyAccessService,
  companyAccessPrincipalTypeOptions,
} from '@proxy/companies';
import { catchError, map, of } from 'rxjs';
import { ErpTableColumn } from '../../erp-shared';
import { CompanyService } from '../../services/company.service';

/**
 * Company Access: who may open which company. A user sees only the companies granted to their
 * user name or to one of their roles.
 */
@Component({
  selector: 'app-company-access',
  templateUrl: './company-access.component.html',
  standalone: false,
})
export class CompanyAccessComponent implements OnInit {
  private readonly destroyRef = inject(DestroyRef);
  private readonly service = inject(CompanyAccessService);
  private readonly identityRoles = inject(IdentityRoleService);
  private readonly companyService = inject(CompanyService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toaster = inject(ToasterService);
  private readonly localization = inject(LocalizationService);

  readonly principalTypes = companyAccessPrincipalTypeOptions;
  readonly companies = signal<CompanyAccessCompanyDto[]>([]);
  readonly roleNames = signal<string[]>([]);
  readonly rows = signal<CompanyAccessDto[]>([]);
  readonly companyFilter = signal<string | null>(null);
  readonly busy = signal(false);

  readonly visibleRows = computed(() => {
    const filter = this.companyFilter();
    return filter ? this.rows().filter(r => r.companyId === filter) : this.rows();
  });

  // The new grant: empty company means every company.
  newCompanyId: string | null = null;
  newPrincipalType = CompanyAccessPrincipalType.Role;
  newPrincipalName = '';

  readonly columns: ErpTableColumn<CompanyAccessDto>[] = [
    { field: 'companyName', labelKey: 'Erp::Company', width: 260 },
    { field: 'principalType', labelKey: 'Erp::PrincipalType', type: 'custom', width: 140 },
    { field: 'principalName', labelKey: 'Erp::PrincipalName', width: 240 },
    { field: 'creationTime', labelKey: 'Erp::CreationTime', type: 'date', width: 150 },
  ];

  ngOnInit(): void {
    this.service
      .getCompanies()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(result => this.companies.set(result.items ?? []));

    // Role names to pick from; without the right to list roles they can still be typed in.
    this.identityRoles
      .getAllList()
      .pipe(
        map(result => (result.items ?? []).map(r => r.name ?? '').filter(Boolean)),
        catchError(() => of([] as string[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(names => this.roleNames.set(names.sort((a, b) => a.localeCompare(b))));

    this.load();
  }

  load(): void {
    this.service
      .getList({})
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(result => this.rows.set(result.items ?? []));
  }

  principalTypeLabel(type: CompanyAccessPrincipalType): string {
    return this.localization.instant(`Erp::Enum:CompanyAccessPrincipalType.${CompanyAccessPrincipalType[type]}`);
  }

  grant(): void {
    const principalName = this.newPrincipalName.trim();
    if (!principalName) {
      return;
    }

    this.busy.set(true);
    this.service
      .create({ companyId: this.newCompanyId ?? undefined, principalType: this.newPrincipalType, principalName })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.busy.set(false);
          this.newPrincipalName = '';
          this.toaster.success('Erp::SavedSuccessfully');
          this.afterChange();
        },
        error: () => this.busy.set(false),
      });
  }

  revoke(row: CompanyAccessDto): void {
    this.confirmation
      .warn('Erp::RevokeAccessConfirm', 'AbpUi::AreYouSure', {
        messageLocalizationParams: [row.companyName ?? '', row.principalName ?? ''],
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return;
        }

        this.busy.set(true);
        this.service
          .delete(row.id)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              this.busy.set(false);
              this.afterChange();
            },
            error: () => this.busy.set(false),
          });
      });
  }

  // The administrator's own company menu follows a change that touches them.
  private afterChange(): void {
    this.load();
    this.companyService.loadCompanies().pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }
}
