export interface PaymentAddDto {
  clientId: number;
  amount: number;
  numberOfSessions: number;
  paymentDate: string; 
  confirmed: boolean;
}