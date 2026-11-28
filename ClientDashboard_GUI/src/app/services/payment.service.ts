import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { environment } from '../environments/environment';
import { Observable } from 'rxjs';
import { PaymentAddDto } from '../models/dtos/payment-add-dto';
import { PaymentRequestUpdateDto } from '../models/dtos/payment-update-request-dto';
import { PaymentResponseDto } from '../models/dtos/payment-response-dto';
import { ApiResponse } from '../models/api-response';

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  http = inject(HttpClient);
  baseUrl = environment.apiUrl;

  getTrainerPayments() : Observable<ApiResponse<PaymentResponseDto[]>>{
    return this.http.get<ApiResponse<PaymentResponseDto[]>>(this.baseUrl + `payment/getAllTrainerPayments`);
  }

  getClientSpecificPayments(clientId: number) : Observable<ApiResponse<PaymentResponseDto[]>>{
    return this.http.get<ApiResponse<PaymentResponseDto[]>>(this.baseUrl + `payment/getClientSpecificPayments?clientId=${clientId}`);
  }

  updatePaymentInfo(paymentInfo: PaymentRequestUpdateDto) : Observable<any> {
    return this.http.put(this.baseUrl + 'payment/updateExistingPayment', paymentInfo);
  }

  addTrainerPayment(paymentInfo: PaymentAddDto) : Observable<any> {
    return this.http.post(this.baseUrl + 'payment/addPayment', paymentInfo); 
  }

  filterOldClientPayments() : Observable<any> {
    return this.http.put(this.baseUrl + `payment/filterClientPayments`, null);
  }

  deleteTrainerPayment(paymentId: number) : Observable<any> {
    return this.http.put(this.baseUrl + `payment/deletePayment?paymentId=${paymentId}`, null);
  }
}
