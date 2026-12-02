import { PagedResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';
import { finalize, map, shareReplay } from 'rxjs/operators';
import { DocumentLineOption, LookupItem, SmartButton } from '../models';
import { ErpTableColumn } from '../table/erp-table.models';
import type { ErpActionCategory } from '../action-bar/action-bar';

/** The page query every record list sends: ABP's paged, sorted, filtered request. */
export interface RecordQuery {
  filter?: string;
  sorting?: string;
  skipCount: number;
  maxResultCount: number;
  /** The list's filter pane conditions as JSON (see `erp-table`). */
  dynamicFilter?: string;
}

export type RecordFieldType =
  | 'text'
  | 'textarea'
  | 'email'
  | 'number'
  | 'currency'
  | 'date'
  | 'select'
  | 'checkbox'
  | 'lookup'
  | 'readonly';

/** One field of a record card. */
export interface RecordField {
  /** Property of the DTO and name of the form control. */
  field: string;
  labelKey: string;
  type: RecordFieldType;
  /** Key of the FastTab the field sits on; the first section when omitted. */
  section?: string;
  required?: boolean;
  maxLength?: number;
  min?: number;
  /** `select` only. */
  options?: DocumentLineOption[];
  /** `lookup` only: key of the registered entity to look the value up in. */
  lookupEntity?: string;
  /** `lookup` only, defaults to `'code'`. */
  lookupValueField?: 'code' | 'id';
  /** `lookup` with `lookupValueField: 'id'`: DTO property holding the code to show for the id. */
  lookupDisplayField?: string;
  /** `lookup` only: allow typed code if not in predefined lookup list. */
  lookupAllowFreeText?: boolean;
  /** Localization key of a hint under the field. */
  helpKey?: string;
  /** Localization key of the placeholder. */
  placeholderKey?: string;
  /** Leaves the field out of the quick-create dialog. */
  cardOnly?: boolean;
  /** Editable on a new record only, e.g. a code other records point at. */
  createOnly?: boolean;
  /** Full row instead of half a row. */
  wide?: boolean;
}

/** A FastTab of the card page. */
export interface RecordSection {
  key: string;
  labelKey: string;
  /** Starts collapsed on the card page for the less used FastTabs. */
  collapsed?: boolean;
}

export type RecordColumnType =
  | 'text'
  | 'number'
  | 'currency'
  | 'boolean'
  | 'select'
  | 'date'
  | 'badge'
  | 'code'
  | 'link'
  | 'datetime'
  | 'switch'
  | 'custom';

/** One column of the full list. */
export interface RecordColumn {
  field: string;
  labelKey: string;
  type?: RecordColumnType;
  /** `select` only: value to label. */
  options?: DocumentLineOption[];
  /** Server-side sortable; defaults to `true`. */
  sortable?: boolean;
  width?: number;
  /** Offered in the list's filter pane; defaults to `true`. Turn off for values the server computes. */
  filterable?: boolean;
  /** Custom badge class string or function */
  badgeClass?: string | ((row: any) => string);
  /** Custom cell CSS class or function */
  cellClass?: string | ((data: any) => string | Record<string, boolean>);
  /** Optional icon prefix for cell */
  icon?: string | ((row: any) => string);
  /** Custom formatter function */
  format?: (value: any, row: any) => string;
  /** Whether to render visual tree indentation */
  indent?: boolean;
  /** Row property for indentation depth */
  indentField?: string;
}

/** A record table's columns as grid columns: the first one links to the card. */
export function toRecordTableColumns(columns: RecordColumn[]): ErpTableColumn[] {
  return columns.map((column, index) => ({
    field: column.field,
    labelKey: column.labelKey,
    type: index === 0 ? 'code' : (column.type ?? 'text'),
    width: column.width,
    sortable: column.sortable !== false,
    filterable: column.filterable !== false,
    options: column.options,
    indent: column.indent,
    indentField: column.indentField,
    cellClass: column.cellClass,
    badgeClass: column.badgeClass,
    icon: column.icon,
    format: column.format,
  }));
}

/** A value of the FactBox on the card page. */
export interface RecordFact {
  labelKey: string;
  value: string | number | boolean | null | undefined;
  /** `key`: the value is a localization key, e.g. an enum member's `Erp::Enum:<Enum>.<Member>`. */
  type?: 'text' | 'currency' | 'number' | 'boolean' | 'key';
  /** Colours a boolean fact red when true, e.g. "Blocked". */
  warnWhenTrue?: boolean;
}

/** An extra action on the card page, e.g. Block / Unblock. */
export interface RecordAction<TDto> {
  key: string;
  labelKey: string;
  icon: string;
  /** Full permission name, e.g. `Erp.Customers.Update`. */
  permission?: string;
  visible?: (dto: TDto) => boolean;
  confirmKey?: string;
  /** The action bar group it is listed under; worked out from the key when omitted. */
  category?: ErpActionCategory;
  /** Also a button at the front of the action bar; worked out from the key when omitted. */
  promoted?: boolean;
  run: (dto: TDto) => Observable<unknown>;
}

/**
 * An action of the whole table, shown on the list page's toolbar: "Suggest Reminders",
 * "Create Finance Charge Memos". The list reloads after it.
 */
export interface RecordListAction {
  key: string;
  labelKey: string;
  icon: string;
  /** Full permission name. */
  permission?: string;
  confirmKey?: string;
  run: () => Observable<unknown>;
}

/**
 * A table of lines shown on a record's card under its fields, e.g. a voucher's lines. The lines are
 * records of another registered entity, opened, added and deleted through its card dialog.
 */
export interface RecordPart<TDto> {
  /** Registry key of the line entity. */
  entity: string;
  /** Heading; the line entity's plural when omitted. */
  titleKey?: string;
  /** The lines of the record. */
  lines(dto: TDto): Observable<Record<string, any>[]>;
  /** Values a new line starts with, e.g. the number of the document it belongs to. */
  newLine?(dto: TDto): Record<string, unknown>;
  /** Fields of the line entity's columns to show, in order; all of them when omitted. */
  columns?: string[];
  /** Currency or number fields totalled under the table. */
  totals?: string[];
  /** Whether lines can be added, changed and deleted; always, when omitted. */
  editable?(dto: TDto): boolean;
}

/**
 * Everything the generic record UI (lookup dropdown, full list, quick card dialog and the card page)
 * needs to know about one master-data table. A descriptor is the only place a table is described:
 * the lookup, the "Search More" list, the dialog and the card page all read it.
 */
export interface RecordEntity<TDto extends { id?: string } = any, TInput = any> {
  /** Registry key, e.g. `customer`. */
  key: string;
  /** Singular and plural localization keys. */
  titleKey: string;
  pluralKey: string;
  icon: string;
  /** Permission prefix; `.Create`, `.Update` and `.Delete` are appended. */
  permission: string;
  /** One permission for New, Edit and Delete, for a table that has no separate ones. */
  editPermission?: string;
  /** Route of the list page; the card page is `[...listRoute, id]`. */
  listRoute?: string[];
  /**
   * Name of the table in the server's entity registry, e.g. `FixedAsset`: the card page then shows
   * the files attached to the record. Defaults to `chatterEntityType`.
   */
  attachmentEntityType?: string;
  /**
   * Shows a picture (avatar) FactBox on the card: a logo, photo or portrait the user can upload.
   * Stored against `attachmentEntityType ?? chatterEntityType`, so one of those must be set.
   */
  picture?: boolean;
  /** A table only posting writes (ledger entries, posted statements): no New, Edit or Delete. */
  readOnly?: boolean;
  /** Records come only from an action (a worksheet's suggestions): Edit and Delete, but no New. */
  noCreate?: boolean;
  /** Chatter thread key for the card page. No chatter when omitted. */
  chatterEntityType?: string;
  /** Optional row-level styling function for table rows and card view. */
  rowClass?: (row: TDto) => string | Record<string, boolean>;

  columns: RecordColumn[];
  fields: RecordField[];
  sections: RecordSection[];

  getList(query: RecordQuery): Observable<PagedResultDto<TDto>>;
  get(id: string): Observable<TDto>;
  create(input: TInput): Observable<TDto>;
  update(id: string, input: TInput): Observable<TDto>;
  delete(id: string): Observable<unknown>;

  /** How a record shows in a lookup: `code` goes in the input, `name` next to it in the list. */
  toItem(dto: TDto): LookupItem;
  /** Form value to create/update DTO. Defaults to the form value itself. */
  toInput?(value: Record<string, unknown>): TInput;
  /** Values of a new record; `term` is what the user typed in the lookup. */
  newRecord(term?: string): Partial<TDto>;
  /**
   * The input for the one-click "Create 'term'". Leave it out when a record needs more than
   * a name: the lookup then offers "Create and edit..." with the term filled in instead.
   */
  quickCreate?(term: string): TInput;

  facts?(dto: TDto): RecordFact[];
  actions?: RecordAction<TDto>[];
  /** Actions of the whole table, on the list page's toolbar. */
  listActions?: RecordListAction[];
  /**
   * Codes of the standard reports on the card's and list's "Report" menu, run for the record's
   * number. Defaults to the shared map `RECORD_REPORTS`.
   */
  reports?: readonly string[];
  /** Smart buttons of the card page. */
  related?(dto: TDto): Observable<SmartButton[]>;
  /** Line tables of the card page, under the fields. */
  parts?: RecordPart<TDto>[];
}

/**
 * The record entities the running app knows, by key. Feature code registers its descriptors once
 * (see `MasterDataEntities`); generic components only ever resolve a key.
 */
@Injectable({ providedIn: 'root' })
export class RecordEntityRegistry {
  private static readonly CACHE_TTL_MS = 30_000;

  private readonly entities = new Map<string, RecordEntity>();
  private readonly recordCache = new Map<string, Map<string, { dto: any; item: LookupItem; expiresAt: number }>>();
  private readonly codeToIdCache = new Map<string, Map<string, string>>();
  private readonly inFlightGet = new Map<string, Observable<LookupItem | null>>();

  register(...entities: RecordEntity[]): void {
    entities.forEach(entity => {
      this.entities.set(entity.key, entity);
      this.invalidate(entity.key);
    });
  }

  find(key: string | null | undefined): RecordEntity | undefined {
    return key ? this.entities.get(key) : undefined;
  }

  get(key: string): RecordEntity {
    const entity = this.find(key);
    if (!entity) {
      throw new Error(`No record entity is registered under "${key}".`);
    }
    return entity;
  }

  get all(): RecordEntity[] {
    return [...this.entities.values()];
  }

  /** Caches a loaded DTO and its lookup item representation for instant card/lookup resolution. */
  cacheRecord(entity: RecordEntity, dto: any): LookupItem | null {
    if (!dto || typeof dto !== 'object') {
      return null;
    }
    const item: LookupItem = { ...entity.toItem(dto), data: dto };
    const id = (dto.id ?? item.id) as string | undefined;
    if (id) {
      let bucket = this.recordCache.get(entity.key);
      if (!bucket) {
        bucket = new Map();
        this.recordCache.set(entity.key, bucket);
      }
      bucket.set(id, {
        dto,
        item,
        expiresAt: Date.now() + RecordEntityRegistry.CACHE_TTL_MS,
      });
      if (item.code) {
        let codeMap = this.codeToIdCache.get(entity.key);
        if (!codeMap) {
          codeMap = new Map();
          this.codeToIdCache.set(entity.key, codeMap);
        }
        codeMap.set(item.code.toLowerCase(), id);
      }
    }
    return item;
  }

  cacheRecords(entity: RecordEntity, dtos: readonly any[] | null | undefined): void {
    if (!dtos?.length) {
      return;
    }
    for (const dto of dtos) {
      this.cacheRecord(entity, dto);
    }
  }

  getCachedRecord(entityKey: string | null | undefined, id: string | null | undefined): any | null {
    if (!entityKey || !id) {
      return null;
    }
    const entry = this.recordCache.get(entityKey)?.get(id);
    if (!entry) {
      return null;
    }
    if (entry.expiresAt <= Date.now()) {
      this.recordCache.get(entityKey)?.delete(id);
      return null;
    }
    return entry.dto;
  }

  getCachedItem(entityKey: string | null | undefined, id: string | null | undefined): LookupItem | null {
    if (!entityKey || !id) {
      return null;
    }
    const entry = this.recordCache.get(entityKey)?.get(id);
    if (!entry) {
      return null;
    }
    if (entry.expiresAt <= Date.now()) {
      this.recordCache.get(entityKey)?.delete(id);
      return null;
    }
    return entry.item;
  }

  getCachedIdByCode(entityKey: string | null | undefined, code: string | null | undefined): string | null {
    if (!entityKey || !code) {
      return null;
    }
    const id = this.codeToIdCache.get(entityKey)?.get(code.toLowerCase());
    if (!id) {
      return null;
    }
    return this.getCachedRecord(entityKey, id) ? id : null;
  }

  invalidate(entityKey: string, id?: string | null): void {
    if (id) {
      this.recordCache.get(entityKey)?.delete(id);
    } else {
      this.recordCache.delete(entityKey);
      this.codeToIdCache.delete(entityKey);
    }
  }

  /**
   * Resolves an entity record by ID into a `LookupItem`, serving from cache when available
   * and deduplicating concurrent in-flight requests for the same ID.
   */
  resolveById(entity: RecordEntity, id: string): Observable<LookupItem | null> {
    const cached = this.getCachedItem(entity.key, id);
    if (cached) {
      return of(cached);
    }
    const inflightKey = `${entity.key}:${id}`;
    const existing = this.inFlightGet.get(inflightKey);
    if (existing) {
      return existing;
    }
    let completed = false;
    const request$ = entity.get(id).pipe(
      map(dto => (dto ? this.cacheRecord(entity, dto) : null)),
      finalize(() => {
        completed = true;
        this.inFlightGet.delete(inflightKey);
      }),
      shareReplay(1),
    );
    if (!completed) {
      this.inFlightGet.set(inflightKey, request$);
    }
    return request$;
  }
}

/** A policy name nobody holds; what a read-only table asks for to change a record. */
export const READ_ONLY_PERMISSION = 'Erp.ReadOnlyTable';

export function recordPermission(entity: RecordEntity, action?: 'Create' | 'Update' | 'Delete'): string {
  if ((action && entity.readOnly) || (action === 'Create' && entity.noCreate)) {
    // Never granted, so every create, edit and delete affordance stays hidden.
    return READ_ONLY_PERMISSION;
  }

  if (action && entity.editPermission) {
    return entity.editPermission;
  }

  return action ? `${entity.permission}.${action}` : entity.permission;
}

export function recordToInput(entity: RecordEntity, value: Record<string, unknown>): unknown {
  return entity.toInput ? entity.toInput(value) : value;
}
