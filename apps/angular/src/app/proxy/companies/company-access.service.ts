import type {
  CompanyAccessCompanyDto,
  CompanyAccessDto,
  CreateCompanyAccessDto,
  GetCompanyAccessListInput,
} from './company-access.models';
import { RestService, Rest } from '@abp/ng.core';
import type { ListResultDto } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class CompanyAccessService {
  apiName = 'Erp';

  create = (input: CreateCompanyAccessDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ListResultDto<CompanyAccessDto>>(
      {
        method: 'POST',
        url: '/api/erp/company-access',
        body: input,
      },
      { apiName: this.apiName, ...config },
    );

  delete = (id: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>(
      {
        method: 'DELETE',
        url: `/api/erp/company-access/${id}`,
      },
      { apiName: this.apiName, ...config },
    );

  getCompanies = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ListResultDto<CompanyAccessCompanyDto>>(
      {
        method: 'GET',
        url: '/api/erp/company-access/companies',
      },
      { apiName: this.apiName, ...config },
    );

  getList = (input: GetCompanyAccessListInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ListResultDto<CompanyAccessDto>>(
      {
        method: 'GET',
        url: '/api/erp/company-access',
        params: { companyId: input.companyId },
      },
      { apiName: this.apiName, ...config },
    );

  constructor(private restService: RestService) {}
}
