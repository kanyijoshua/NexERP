import { LocalizationService, PermissionService } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { Component, DestroyRef, HostListener, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormGroup } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable, Subscription, of } from 'rxjs';
import { catchError, finalize, switchMap } from 'rxjs/operators';
import {
  ErpBarAction,
  FactBoxVisibilityService,
  RecordAction,
  RecordEntity,
  RecordEntityRegistry,
  RecordFact,
  SmartButton,
  buildRecordForm,
  patchRecordForm,
  recordReportCodes,
  recordPermission,
  recordToInput,
} from '../../erp-shared';
import { RecordApprovalDto, RecordApprovalService } from '@proxy/workflows';
import { CompanyService } from '../../services/company.service';

/** The id segment of the card route that opens an empty card. */
export const NEW_RECORD_ID = 'new';

/**
 * The card page of a master-data record, driven by the route's
 * `entity`: FastTabs of fields, a FactBox of figures, actions (Block, Delete, New), smart buttons
 * to related documents and the record's chatter. `/new` opens an empty card.
 */
/** Keys of the record's own actions on the bar; prefixed so they never meet an entity action's key. */
const MANAGE_REFRESH = '$refresh';
const MANAGE_COPY = '$copy';
const MANAGE_LINK = '$link';
const MANAGE_DELETE = '$delete';
const APPROVAL_SEND = '$approval-send';
const APPROVAL_CANCEL = '$approval-cancel';

/** DocumentStatus values a record approval moves through. */
const APPROVAL_OPEN = 0;
const APPROVAL_RELEASED = 1;
const APPROVAL_PENDING = 2;

@Component({
  selector: 'app-record-card',
  templateUrl: './record-card.component.html',
  standalone: false,
})
export class RecordCardComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly registry = inject(RecordEntityRegistry);
  private readonly permissions = inject(PermissionService);
  private readonly toaster = inject(ToasterService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly companyService = inject(CompanyService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly factBoxVisibility = inject(FactBoxVisibilityService);
  private readonly recordApprovals = inject(RecordApprovalService);
  private readonly localization = inject(LocalizationService);

  /** The record's approval, when a workflow applies to its table; null otherwise. */
  approval: RecordApprovalDto | null = null;
  private approvalLoadedFor: string | null = null;

  /** Whether the side FactBox pane is shown; one remembered choice for every card. */
  readonly showFactBox = this.factBoxVisibility.visible;

  entity!: RecordEntity;
  id: string | null = null;
  record: Record<string, any> | null = null;
  form: FormGroup | null = null;
  related: SmartButton[] = [];

  title = '';
  /** The record's name alone, for the avatar's initials. */
  pictureName = '';
  facts: RecordFact[] = [];
  actions: RecordAction<any>[] = [];
  /** The action bar: the entity's actions in their groups, then the record's own (refresh, copy, link, delete). */
  barActions: ErpBarAction[] = [];
  /** Standard reports of the card's "Report" menu. */
  reportCodes: readonly string[] = [];
  /** The record's number, which the reports filter on. */
  recordNo: string | null = null;

  isBusy = false;
  canEdit = false;
  canDelete = false;

  private relatedLoadedFor: string | null = null;
  private relatedSub?: Subscription;

  get createPermission(): string {
    return recordPermission(this.entity, 'Create');
  }

  get isNew(): boolean {
    return !this.id;
  }

  /** The server table of the record, as attachments, chatter and approvals name it. */
  get tableName(): string | null {
    return this.entity.attachmentEntityType ?? this.entity.chatterEntityType ?? null;
  }

  /** The table the record's picture is stored against, or null when the card shows no picture. */
  get pictureEntityType(): string | null {
    return this.entity.picture ? (this.entity.attachmentEntityType ?? this.entity.chatterEntityType ?? null) : null;
  }

  get listRoute(): string[] {
    return this.entity.listRoute ?? ['/erp'];
  }

  ngOnInit(): void {
    const entityKey = this.resolveEntityKey();
    if (!entityKey) {
      this.toaster.error('Erp::RecordNotFound');
      this.router.navigate(['/erp']);
      return;
    }
    this.entity = this.registry.get(entityKey);

    // The same component serves every id of the table, so it follows the route rather than reading it once.
    this.route.paramMap
      .pipe(
        switchMap(params => {
          const id = params.get('id');
          const nextId = !id || id === NEW_RECORD_ID ? null : id;
          if (nextId !== this.id) {
            this.form = null;
            this.record = null;
            this.related = [];
            this.relatedLoadedFor = null;
          }
          this.id = nextId;
          if (this.id) {
            const preview = this.getPreviewRecord(this.id);
            if (preview) {
              this.show(preview);
            }
          }
          return this.load();
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(record => {
        if (record) {
          if (this.id) {
            this.registry.cacheRecord(this.entity, record);
          }
          this.show(record);
        }
      });

    // A record belongs to one company; after switching there is nothing to show here.
    this.companyService.companyChanged$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.router.navigate(this.listRoute));
  }

  /** Ctrl+S saves. */
  @HostListener('document:keydown.control.s', ['$event'])
  onSaveShortcut(event: Event): void {
    event.preventDefault();
    this.save();
  }

  /** Alt+F2 shows or hides the FactBox pane. */
  @HostListener('document:keydown', ['$event'])
  onFactBoxShortcut(event: KeyboardEvent): void {
    if (FactBoxVisibilityService.isToggleShortcut(event)) {
      event.preventDefault();
      this.toggleFactBox();
    }
  }

  toggleFactBox(): void {
    this.factBoxVisibility.toggle();
  }

  save(): void {
    if (!this.form || this.isBusy || !this.canEdit) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const input = recordToInput(this.entity, this.form.getRawValue());
    const request$ = this.id ? this.entity.update(this.id, input) : this.entity.create(input);

    this.isBusy = true;
    request$
      .pipe(
        finalize(() => (this.isBusy = false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(saved => {
        this.registry.cacheRecord(this.entity, saved);
        this.toaster.success('Erp::SavedSuccessfully');
        if (this.isNew) {
          // The URL now names the record, so a refresh reopens it.
          this.router.navigate([...this.listRoute, saved.id], { replaceUrl: true });
        } else {
          this.show(saved, true);
        }
      });
  }

  discard(): void {
    this.show(this.record ?? this.entity.newRecord(), true);
  }

  newRecord(): void {
    this.router.navigate([...this.listRoute, NEW_RECORD_ID]);
  }

  /**
   * Opens a new card filled with this record's values, without its id and number, so a similar
   * record is quick to set up. Nothing is saved until the user saves the new card.
   */
  copyRecord(): void {
    const record = this.record;
    if (!record) {
      return;
    }
    const code = this.entity.toItem(record).code;
    const copy: Record<string, any> = {};
    for (const [field, value] of Object.entries(record)) {
      if (field === 'id' || field === 'concurrencyStamp' || (code && value === code)) {
        continue;
      }
      copy[field] = value;
    }
    this.router.navigate([...this.listRoute, NEW_RECORD_ID], { state: { copyOf: copy } });
  }

  /** Puts the address of this card on the clipboard, to share the record. */
  copyLink(): void {
    const url = window.location.href;
    const done = () => this.toaster.success('Erp::LinkCopied');
    if (navigator.clipboard?.writeText) {
      navigator.clipboard.writeText(url).then(done, () => this.toaster.error(url));
    } else {
      this.toaster.info(url);
    }
  }

  remove(): void {
    const id = this.id;
    if (!id) {
      return;
    }
    this.confirmation
      .warn('Erp::ItemWillBeDeletedMessage', 'Erp::AreYouSure')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return;
        }
        this.isBusy = true;
        this.entity
          .delete(id)
          .pipe(
            finalize(() => (this.isBusy = false)),
            takeUntilDestroyed(this.destroyRef),
          )
          .subscribe(() => {
            this.registry.invalidate(this.entity.key, id);
            this.toaster.success('Erp::DeletedSuccessfully');
            this.router.navigate(this.listRoute);
          });
      });
  }

  /** Runs an action picked on the action bar. */
  runBarAction(action: ErpBarAction): void {
    switch (action.key) {
      case MANAGE_REFRESH:
        this.refreshRecord();
        return;
      case MANAGE_COPY:
        this.copyRecord();
        return;
      case MANAGE_LINK:
        this.copyLink();
        return;
      case MANAGE_DELETE:
        this.remove();
        return;
      case APPROVAL_SEND:
        this.changeApproval(true);
        return;
      case APPROVAL_CANCEL:
        this.changeApproval(false);
        return;
    }
    const recordAction = this.actions.find(a => a.key === action.key);
    if (recordAction) {
      this.run(recordAction);
    }
  }

  run(action: RecordAction<any>): void {
    const record = this.record;
    if (!record || this.isBusy) {
      return;
    }
    const confirmed$: Observable<Confirmation.Status> = action.confirmKey
      ? this.confirmation.warn(action.confirmKey, 'Erp::AreYouSure')
      : of(Confirmation.Status.confirm);

    confirmed$
      .pipe(
        switchMap(status => {
          if (status !== Confirmation.Status.confirm) {
            return of(null);
          }
          this.isBusy = true;
          return action.run(record).pipe(
            switchMap(() => this.load()),
            finalize(() => (this.isBusy = false)),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(reloaded => {
        if (reloaded) {
          this.registry.cacheRecord(this.entity, reloaded);
          this.toaster.success('Erp::SavedSuccessfully');
          this.relatedLoadedFor = null;
          this.show(reloaded, true);
        }
      });
  }

  /**
   * Re-reads the record after one of its lines changed, for the totals. Unsaved edits on the
   * card are kept: only the figures beside them are refreshed then.
   */
  refreshRecord(): void {
    this.load()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(record => {
        if (!record) return;
        this.registry.cacheRecord(this.entity, record);
        this.relatedLoadedFor = null;
        if (this.form?.dirty) {
          this.record = record;
          this.updateComputedProperties();
        } else {
          this.show(record);
        }
      });
  }

  /** Reads whether a workflow applies to the record's table and where its approval stands. */
  private loadApproval(force = false): void {
    const table = this.tableName;
    const key = table && this.id ? `${table}:${this.id}` : null;
    if (!key) {
      this.approval = null;
      this.approvalLoadedFor = null;
      return;
    }

    if (!force && this.approvalLoadedFor === key) {
      return;
    }

    this.approvalLoadedFor = key;
    this.recordApprovals
      .get(table!, this.id!, { skipHandleError: true })
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(approval => {
        if (this.approvalLoadedFor === key) {
          this.approval = approval;
          this.updateComputedProperties();
        }
      });
  }

  /** Sends the record for approval, or withdraws its request. */
  private changeApproval(send: boolean): void {
    const table = this.tableName;
    if (!table || !this.id || this.isBusy) {
      return;
    }

    const input = { tableName: table, recordId: this.id };
    this.isBusy = true;
    (send ? this.recordApprovals.sendRequest(input) : this.recordApprovals.cancelRequest(input))
      .pipe(
        finalize(() => (this.isBusy = false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(approval => {
        this.approval = approval;
        this.toaster.success(send ? 'Erp::SavedSuccessfully' : 'Erp::ApprovalRequestCanceled');
        this.updateComputedProperties();
      });
  }

  private approvalStatusKey(): string | null {
    switch (this.approval?.status) {
      case APPROVAL_PENDING:
        return 'Erp::RecordApprovalStatus.PendingApproval';
      case APPROVAL_RELEASED:
        return 'Erp::RecordApprovalStatus.Released';
      case APPROVAL_OPEN:
        return 'Erp::RecordApprovalStatus.Open';
      default:
        return this.approval?.hasWorkflow ? 'Erp::RecordApprovalStatus.Open' : null;
    }
  }

  private resolveEntityKey(): string {
    let curr: ActivatedRoute | null = this.route;
    while (curr) {
      const key = curr.snapshot?.data?.['entity'];
      if (key) {
        return key;
      }
      curr = curr.parent;
    }
    return '';
  }

  private updateComputedProperties(): void {
    if (!this.record || this.isNew) {
      this.title = '';
      this.pictureName = '';
      this.facts = [];
      this.actions = [];
      this.barActions = [];
      this.reportCodes = [];
      this.recordNo = null;
      return;
    }
    const item = this.entity.toItem(this.record);
    this.title = [item.code, item.name].filter(Boolean).join(' · ');
    this.pictureName = item.name || item.code || '';
    this.recordNo = item.code || null;
    this.reportCodes = recordReportCodes(this.entity);
    this.facts = this.entity.facts ? this.entity.facts(this.record) : [];
    const approvalStatus = this.approvalStatusKey();
    if (approvalStatus) {
      this.facts = [...this.facts, { labelKey: 'Erp::ApprovalStatus', value: this.localization.instant(approvalStatus) }];
    }
    this.actions = (this.entity.actions ?? []).filter(a => !a.visible || a.visible(this.record));
    const pending = this.approval?.status === APPROVAL_PENDING;
    const approvalActions: ErpBarAction[] = this.approval?.hasWorkflow || pending
      ? [
          pending
            ? { key: APPROVAL_CANCEL, labelKey: 'Erp::CancelApprovalRequest', icon: 'fas fa-ban', category: 'approval', promoted: false }
            : { key: APPROVAL_SEND, labelKey: 'Erp::SendApprovalRequest', icon: 'fas fa-paper-plane', category: 'approval', promoted: true },
        ]
      : [];
    this.barActions = [
      ...this.actions.map(a => ({
        key: a.key,
        labelKey: a.labelKey,
        icon: a.icon,
        permission: a.permission,
        category: a.category,
        promoted: a.promoted,
      })),
      ...approvalActions,
      { key: MANAGE_REFRESH, labelKey: 'Erp::Refresh', icon: 'fas fa-rotate', category: 'manage', promoted: false },
      { key: MANAGE_COPY, labelKey: 'Erp::CopyRecord', icon: 'fas fa-copy', category: 'manage', promoted: false, permission: this.createPermission },
      { key: MANAGE_LINK, labelKey: 'Erp::CopyLink', icon: 'fas fa-link', category: 'manage', promoted: false },
      ...(this.canDelete
        ? [{ key: MANAGE_DELETE, labelKey: 'Erp::Delete', icon: 'fas fa-trash', category: 'manage' as const, promoted: false, danger: true }]
        : []),
    ];
  }

  private load(): Observable<Record<string, any> | null> {
    if (!this.id) {
      const copyOf = typeof history !== 'undefined' ? (history.state?.copyOf as Record<string, any> | undefined) : undefined;
      return of(copyOf ? { ...this.entity.newRecord(), ...copyOf } : this.entity.newRecord());
    }
    return this.entity.get(this.id).pipe(
      catchError(() => {
        this.toaster.error('Erp::RecordNotFound');
        this.router.navigate(this.listRoute);
        return of(null);
      }),
    );
  }

  private getPreviewRecord(id: string): Record<string, any> | null {
    const stateRecord = typeof history !== 'undefined' ? (history.state?.record as Record<string, any> | undefined) : undefined;
    if (stateRecord && stateRecord['id'] === id) {
      return stateRecord;
    }
    return this.registry.getCachedRecord(this.entity.key, id);
  }

  private show(record: Record<string, any>, forceRebuild = false): void {
    this.record = record;
    this.canEdit = this.permissions.getGrantedPolicy(
      recordPermission(this.entity, this.isNew ? 'Create' : 'Update'),
    );
    this.canDelete =
      !this.isNew && this.permissions.getGrantedPolicy(recordPermission(this.entity, 'Delete'));

    if (this.form && !forceRebuild && !this.form.dirty) {
      patchRecordForm(this.entity, this.form, record, {
        isNew: this.isNew,
        readonly: !this.canEdit,
      });
    } else {
      this.form = buildRecordForm(this.entity, record, {
        isNew: this.isNew,
        readonly: !this.canEdit,
      });
    }
    this.updateComputedProperties();
    this.loadApproval();

    if (this.isNew || !this.entity.related) {
      this.related = [];
      this.relatedLoadedFor = null;
      return;
    }

    const relatedKey = `${this.entity.key}:${this.id ?? record['id'] ?? ''}`;
    if (this.relatedLoadedFor !== relatedKey) {
      this.relatedLoadedFor = relatedKey;
      this.related = [];
      this.relatedSub?.unsubscribe();
      this.relatedSub = this.entity
        .related(record)
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(buttons => (this.related = buttons));
    }
  }
}
