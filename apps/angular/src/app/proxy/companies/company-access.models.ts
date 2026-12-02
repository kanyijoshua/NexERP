import type { EntityDto } from '@abp/ng.core';
import { mapEnumToOptions } from '@abp/ng.core';

export enum CompanyAccessPrincipalType {
  User = 0,
  Role = 1,
}

export const companyAccessPrincipalTypeOptions = mapEnumToOptions(CompanyAccessPrincipalType);

export interface CompanyAccessDto extends EntityDto<string> {
  companyId?: string;
  companyName?: string;
  principalType: CompanyAccessPrincipalType;
  principalName?: string;
  creationTime?: string;
}

export interface CompanyAccessCompanyDto extends EntityDto<string> {
  name?: string;
  isDefault: boolean;
}

export interface GetCompanyAccessListInput {
  companyId?: string;
}

export interface CreateCompanyAccessDto {
  /** Empty grants every company. */
  companyId?: string;
  principalType: CompanyAccessPrincipalType;
  principalName: string;
}
