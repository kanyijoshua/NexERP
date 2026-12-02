import { permissionGuard } from '@abp/ng.core';
import { moduleGuard } from '../services/module.guard';
import { NgModule } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { RouterModule, Routes } from '@angular/router';
import { ErpSharedModule } from '../erp-shared/erp-shared.module';
import { ApprovalUserSetupComponent } from './approval-user-setup/approval-user-setup.component';
import { DataExportComponent } from './data-export/data-export.component';
import { DimensionsComponent } from './dimensions/dimensions.component';
import { DocumentSetupComponent } from './document-setup/document-setup.component';
import { GeneralLedgerSetupComponent } from './general-ledger-setup/general-ledger-setup.component';
import { FaSetupComponent } from './fa-setup/fa-setup.component';
import { ManufacturingSetupComponent } from './manufacturing-setup/manufacturing-setup.component';
import { ServiceSetupComponent } from './service-setup/service-setup.component';
import { PensionSetupComponent } from './pension-setup/pension-setup.component';
import { AcademicSetupComponent } from './academic-setup/academic-setup.component';
import { CashManagementSetupComponent } from './cash-management-setup/cash-management-setup.component';
import { PayrollSetupComponent } from './payroll-setup/payroll-setup.component';
import { HumanResourcesSetupComponent } from './human-resources-setup/human-resources-setup.component';
import { InventorySetupComponent } from './inventory-setup/inventory-setup.component';
import { ModulesComponent } from './modules/modules.component';
import { NoSeriesComponent } from './no-series/no-series.component';
import { ProfilesComponent } from './profiles/profiles.component';
import { CompanyAccessComponent } from './company-access/company-access.component';
import { ThemeSettingsComponent } from './theme/theme-settings.component';
import { WebServicesComponent } from './web-services/web-services.component';
import { WebhooksComponent } from './webhooks/webhooks.component';
import { WorkflowsComponent } from './workflows/workflows.component';
import { JobQueueComponent } from './job-queue/job-queue.component';

const routes: Routes = [
  { path: '', redirectTo: 'modules', pathMatch: 'full' },
  {
    path: 'modules',
    component: ModulesComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Modules' },
  },
  {
    path: 'general-ledger',
    component: GeneralLedgerSetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.GeneralLedgerSetup' },
  },
  {
    path: 'dimensions',
    component: DimensionsComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Dimensions' },
  },
  {
    path: 'inventory',
    component: InventorySetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.InventorySetup' },
  },
  {
    path: 'human-resources',
    component: HumanResourcesSetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.HumanResourcesSetup' },
  },
  {
    path: 'fa-setup',
    component: FaSetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.FixedAssetSetup' },
  },
  {
    path: 'service-setup',
    component: ServiceSetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.ServiceSetup' },
  },
  {
    path: 'manufacturing-setup',
    component: ManufacturingSetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.ManufacturingSetup' },
  },
  {
    path: 'pension-setup',
    component: PensionSetupComponent,
    canActivate: [permissionGuard, moduleGuard],
    data: { requiredPolicy: 'Erp.PensionSetup', module: 'Pensions' },
  },
  {
    path: 'academic-setup',
    component: AcademicSetupComponent,
    canActivate: [permissionGuard, moduleGuard],
    data: { requiredPolicy: 'Erp.AcademicSetup', module: 'Academics' },
  },
  {
    path: 'cash-management',
    component: CashManagementSetupComponent,
    canActivate: [permissionGuard, moduleGuard],
    data: { requiredPolicy: 'Erp.PaymentVoucherSetup', module: 'CashManagement' },
  },
  {
    path: 'payroll',
    component: PayrollSetupComponent,
    canActivate: [permissionGuard, moduleGuard],
    data: { requiredPolicy: 'Erp.PayrollSetup', module: 'Payroll' },
  },
  {
    path: 'no-series',
    component: NoSeriesComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.NoSeries' },
  },
  {
    path: 'document-numbering',
    component: DocumentSetupComponent,
    canActivate: [permissionGuard],
    // The page lists the series to choose from, so it needs to read them too.
    data: { requiredPolicy: 'Erp.NoSeries && (Erp.SalesSetup || Erp.PurchaseSetup)' },
  },
  {
    path: 'workflows',
    component: WorkflowsComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Workflows' },
  },
  {
    path: 'approval-users',
    component: ApprovalUserSetupComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.ApprovalUserSetup' },
  },
  {
    path: 'web-services',
    component: WebServicesComponent,
    canActivate: [permissionGuard],
    // The page lists the tables that may be published, which comes from the export service.
    data: { requiredPolicy: 'Erp.WebServices && Erp.DataExport' },
  },
  {
    path: 'webhooks',
    component: WebhooksComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Webhooks && Erp.DataExport' },
  },
  {
    path: 'job-queue',
    component: JobQueueComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.JobQueue' },
  },
  {
    path: 'profiles',
    component: ProfilesComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Profiles' },
  },
  {
    path: 'company-access',
    component: CompanyAccessComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Companies.ManageAccess' },
  },
  {
    path: 'theme',
    component: ThemeSettingsComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.Theme' },
  },
  {
    path: 'data-export',
    component: DataExportComponent,
    canActivate: [permissionGuard],
    data: { requiredPolicy: 'Erp.DataExport' },
  },
];

@NgModule({
  declarations: [
    ModulesComponent,
    NoSeriesComponent,
    DocumentSetupComponent,
    GeneralLedgerSetupComponent,
    DimensionsComponent,
    InventorySetupComponent,
    HumanResourcesSetupComponent,
    FaSetupComponent,
    ManufacturingSetupComponent,
    ServiceSetupComponent,
    PensionSetupComponent,
    AcademicSetupComponent,
    CashManagementSetupComponent,
    PayrollSetupComponent,
    WorkflowsComponent,
    ApprovalUserSetupComponent,
    WebServicesComponent,
    WebhooksComponent,
    JobQueueComponent,
    DataExportComponent,
    ThemeSettingsComponent,
    ProfilesComponent,
    CompanyAccessComponent,
  ],
  imports: [ErpSharedModule, MatButtonModule, MatButtonToggleModule, RouterModule.forChild(routes)],
})
export class SetupModule {}
