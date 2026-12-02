import type { RecordApprovalDto, RecordApprovalInput } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class RecordApprovalService {
  apiName = 'Erp';

  cancelRequest = (input: RecordApprovalInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, RecordApprovalDto>(
      {
        method: 'POST',
        url: '/api/erp/record-approval/cancel-request',
        body: input,
      },
      { apiName: this.apiName, ...config },
    );

  get = (tableName: string, recordId: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, RecordApprovalDto>(
      {
        method: 'GET',
        url: '/api/erp/record-approval',
        params: { tableName, recordId },
      },
      { apiName: this.apiName, ...config },
    );

  sendRequest = (input: RecordApprovalInput, config?: Partial<Rest.Config>) =>
    this.restService.request<any, RecordApprovalDto>(
      {
        method: 'POST',
        url: '/api/erp/record-approval/send-request',
        body: input,
      },
      { apiName: this.apiName, ...config },
    );

  constructor(private restService: RestService) {}
}
