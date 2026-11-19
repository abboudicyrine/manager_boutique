import { ChangeDetectionStrategy, Component, computed, effect, input, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';

export type CrudRow = { id: number;[key: string]: any };

export interface CrudOption {
  label: string;
  value: any;
}

export interface CrudColumn {
  field: string;
  header: string;
  widthClass?: string;
  type?: 'text' | 'number' | 'boolean' | 'select';
  placeholder?: string;
  required?: boolean;
  readonly?: (row: CrudRow) => boolean;

  // select
  options?: CrudOption[] | ((row: CrudRow) => CrudOption[]);
  optionLabel?: string; // default 'label'
  optionValue?: string; // default 'value'
}

@Component({
  standalone: true,
  selector: 'app-table',
  imports: [CommonModule, FormsModule, TableModule, ButtonModule, InputTextModule, InputNumberModule, TagModule, SelectModule, CheckboxModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
  <div class="rounded-2xl border border-surface-200 dark:border-surface-700 bg-white dark:bg-surface-900 shadow-sm overflow-hidden">
  <!-- Header / Toolbar -->
  <div
    class="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between
           px-4 sm:px-6 py-4 border-b border-surface-200 dark:border-surface-700"
  >
    <div>
      <div class="font-semibold text-base sm:text-lg">{{ tableTitle() }}</div>
      <div class="text-xs sm:text-sm text-surface-500 dark:text-surface-400">
        Total: <span class="font-medium">{{ sourceRows().length }}</span>
        <span class="mx-2">•</span>
        Selected: <span class="font-medium">{{ selectedCount() }}</span>

        @if (dirtyCount() > 0) {
          <span class="mx-2">•</span>
          <span class="font-medium text-orange-600">{{ dirtyCount() }} pending</span>
        }
      </div>
    </div>

    <div class="flex flex-wrap items-center justify-end gap-2">
      @if (loading()) {
        <p-tag severity="info" value="Loading..."></p-tag>
      }
      @if (dirtyCount() > 0) {
        <p-tag severity="warn" [value]="dirtyCount() + ' changes'"></p-tag>
      }

      <p-button
        icon="pi pi-refresh"
        severity="secondary"
        [outlined]="true"
        [rounded]="true"
        (onClick)="onRefresh()"
        [disabled]="loading()"
        ariaLabel="Refresh"
      ></p-button>

      <p-button
        icon="pi pi-plus"
        [outlined]="true"
        [rounded]="true"
        (onClick)="onAddRow()"
        [disabled]="loading()"
        ariaLabel="Add row"
      ></p-button>

      <p-button
        icon="pi pi-save"
        severity="success"
        [outlined]="true"
        [rounded]="true"
        (onClick)="onSaveAll()"
        [disabled]="loading() || dirtyCount() === 0"
        ariaLabel="Save"
      ></p-button>

      <p-button
        icon="pi pi-trash"
        severity="danger"
        [outlined]="true"
        [rounded]="true"
        (onClick)="onDeleteSelected()"
        [disabled]="loading() || selectedCount() === 0"
        ariaLabel="Delete selected"
      ></p-button>
    </div>
  </div>

  <!-- Error -->
  @if (error()) {
    <div class="px-4 sm:px-6 pt-4">
      <div class="rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-red-700">{{ error() }}</div>
    </div>
  }

  <!-- Table -->
  <div class="px-3 sm:px-6 py-6">
    <p-table
      [value]="rows()"
      dataKey="id"
      [(selection)]="selectionModel"
      [rowHover]="true"
      [paginator]="true"
      [rows]="rowsPerPage()"
      [rowsPerPageOptions]="rowsPerPageOptions()"
      [showCurrentPageReport]="true"
      [alwaysShowPaginator]="false"
      [paginatorDropdownAppendTo]="'body'"
      responsiveLayout="scroll"
      styleClass="app-table p-datatable-gridlines"
    >
      <!-- Header -->
      <ng-template pTemplate="header">
        <tr class="header-row">
          <th class="w-12 first-col"><p-tableHeaderCheckbox /></th>
          <th class="w-24 hidden sm:table-cell">N°</th>

          @for (col of columns(); track col.field) {
            <th [class]="col.widthClass ?? ''">
              {{ col.header }}
            </th>
          }

          <th class="w-24 sm:hidden last-col"></th>
        </tr>
      </ng-template>

      <!-- Body -->
      <ng-template pTemplate="body" let-row>
        <tr class="transition-colors hover:bg-surface-50 dark:hover:bg-surface-800/40">
          <td><p-tableCheckbox [value]="row" [disabled]="row.id < 0" /></td>

          <td class="font-medium hidden sm:table-cell">
            @if (row.id > 0) {
              <span>{{ row.id }}</span>
            } @else {
              <span class="text-surface-500 dark:text-surface-200">NEW</span>
            }
          </td>

          @for (col of columns(); track col.field) {
            <td>
              @switch (col.type ?? 'text') {

                @case ('boolean') {
                  <div class="flex items-center justify-center">
                    <p-checkbox 
                      binary="true"
                      [(ngModel)]="row[col.field]"
                      (onChange)="markDirty(row)"
                      [disabled]="isReadonly(col, row) || loading()">
                      </p-checkbox> 
                  </div>
                }

                @case ('select') {
                  <p-select
                    class="w-full"
                    filterBy="label"
                    [placeholder]="col.placeholder ?? col.header"
                    [options]="getOptions(col, row)"
                    [optionLabel]="col.optionLabel ?? 'label'"
                    [optionValue]="col.optionValue ?? 'value'"
                    [appendTo]="'body'"
                    [filter]="true"
                    [(ngModel)]="row[col.field]"
                    (onChange)="markDirty(row)"
                    [disabled]="isReadonly(col, row) || loading()"
                  ></p-select>
                }

                @case ('number') {
                    <p-inputNumber
                      class="w-full"
                      [(ngModel)]="row[col.field]"
                      (onInput)="markDirty(row)"
                      [useGrouping]="true"
                      [placeholder]="col.placeholder ?? col.header"
                      [disabled]="isReadonly(col, row) || loading()"
                      inputStyleClass="w-full"
                    />
                }

                @default {
                  <input
                    pInputText
                    class="w-full"
                    type="text"
                    [(ngModel)]="row[col.field]"
                    (ngModelChange)="markDirty(row)"
                    [placeholder]="col.placeholder ?? col.header"
                    [disabled]="isReadonly(col, row) || loading()"
                  />
                }

              }
            </td>
          }

          <td class="sm:hidden font-medium">
            @if (row.id > 0) {
              <span>{{ row.id }}</span>
            } @else {
              <span class="text-surface-500 dark:text-surface-200">NEW</span>
            }
          </td>
        </tr>
      </ng-template>

      <!-- Empty -->
      <ng-template pTemplate="emptymessage">
        <tr>
          <td
            [attr.colspan]="colspan()"
            class="py-12 text-center text-surface-500 dark:text-surface-200"
          >
            {{ emptyMessage() }}
          </td>
        </tr>
      </ng-template>
    </p-table>
  </div>

  <!-- Footer -->
  <div
    class="px-4 sm:px-6 py-4 border-t border-surface-200 dark:border-surface-700
           text-sm text-surface-500 dark:text-surface-200"
  >
    Showing {{ rows().length }} contents
  </div>
</div>

  `
})
export class AppTable {

  // ===== Inputs  =====
  tableTitle = input<string>('List');
  columns = input<CrudColumn[]>([]);
  data = input<() => CrudRow[]>(() => []);
  loading = input<boolean>(false);
  error = input<string | null>(null);

  load = input<() => void>(() => { });
  create = input<(payload: any) => void>(() => { });
  remove = input<(id: number) => void>(() => { });
  updateMany = input<(patches: Array<{ id: number; patch: any }>) => void>(() => { });

  rowsPerPage = input<number>(10);
  rowsPerPageOptions = input<number[]>([10, 20, 50]);
  emptyMessage = input<string>('No content found.');

  // ===== Local state =====
  private readonly localRows = signal<CrudRow[]>([]);
  private readonly selectionSig = signal<CrudRow[]>([]);
  private readonly dirtyCountSig = signal(0);
  private readonly dirty = new Map<number, any>();
  private tempId = -1;

  // load once (safe)
  private readonly loadedOnce = signal(false);
  constructor() {
    effect(() => {
      const fn = this.load();
      if (!this.loadedOnce() && fn) {
        this.loadedOnce.set(true);
        fn();
      }
    });
  }

  // 2-way bridge for p-table selection
  get selectionModel(): CrudRow[] {
    return this.selectionSig();
  }
  set selectionModel(v: CrudRow[]) {
    this.selectionSig.set(v ?? []);
  }

  sourceRows = computed(() => this.data()() ?? []);
  rows = computed(() => (this.localRows().length ? this.localRows() : this.sourceRows()));

  dirtyCount = computed(() => this.dirtyCountSig());
  selectedCount = computed(() => this.selectionSig().filter(r => r.id > 0).length);
  colspan = computed(() => 1 + 1 + (this.columns()?.length ?? 0) + 1);

  getOptions(col: CrudColumn, row: CrudRow): CrudOption[] {
    const o = col.options ?? [];
    return typeof o === 'function' ? o(row) : o;
  }

  private setDirty(id: number, patch: any) {
    this.dirty.set(id, patch);
    this.dirtyCountSig.set(this.dirty.size);
  }

  private clearDirty() {
    this.dirty.clear();
    this.dirtyCountSig.set(0);
  }

  onRefresh() {
    this.localRows.set([]);
    this.selectionSig.set([]);
    this.clearDirty();
    this.load()();
  }

  onAddRow() {
    if (this.localRows().length === 0) {
      this.localRows.set(this.sourceRows().map(r => ({ ...r })));
    }

    const draft: CrudRow = { id: this.tempId-- };
    for (const c of this.columns()) {
      if (c.type === 'boolean') draft[c.field] = false;
      else if (c.type === 'number') draft[c.field] = null;
      else if (c.type === 'select') draft[c.field] = null; // or first option value if you want
      else draft[c.field] = '';
    }

    this.localRows.update(curr => [draft, ...curr]);
    this.markDirty(draft);
  }

  markDirty(row: CrudRow) {
    if (this.localRows().length === 0) {
      this.localRows.set(this.sourceRows().map(r => ({ ...r })));
    }

    const patch: any = {};
    for (const c of this.columns()) patch[c.field] = row[c.field];
    this.setDirty(row.id, patch);
  }

  onSaveAll() {
    if (this.dirty.size === 0) return;

    const creates: any[] = [];
    const updates: Array<{ id: number; patch: any }> = [];

    for (const [id, patch] of this.dirty.entries()) {
      const missingRequired = this.columns().some(c => c.required && (patch[c.field] === '' || patch[c.field] == null));
      if (missingRequired) continue;

      if (id < 0) creates.push(patch);
      else updates.push({ id, patch });
    }

    if (updates.length) this.updateMany()(updates);
    for (const c of creates) this.create()(c);

    this.localRows.set([]);
    this.selectionSig.set([]);
    this.clearDirty();
  }

  onDeleteSelected() {
    const ids = this.selectionSig().filter(r => r.id > 0).map(r => r.id);
    if (!ids.length) return;

    for (const id of ids) this.remove()(id);

    if (this.localRows().length) {
      this.localRows.update(curr => curr.filter(r => !ids.includes(r.id)));
    }
    for (const id of ids) this.dirty.delete(id);
    this.dirtyCountSig.set(this.dirty.size);

    this.selectionSig.set([]);
  }

  isReadonly(col: CrudColumn, row: CrudRow): boolean {
    return !!col.readonly?.(row);
  }
}
